namespace IplMerchandise.Infrastructure.Repositories;

/// <summary>Acquires renewable customer-scoped workflow leases using Cosmos DB documents.</summary>
public sealed class CosmosCartMutationLock : ICartMutationLock
{
    private const string LockId = "cart-mutation";
    private static readonly TimeSpan LeaseDuration = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan RenewalInterval = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan RetryInterval = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan AcquisitionTimeout = LeaseDuration + RetryInterval;

    private readonly Container _container;

    /// <summary>Creates the Cosmos-backed cart workflow lock.</summary>
    public CosmosCartMutationLock(CosmosClient cosmosClient, string databaseName)
    {
        ArgumentNullException.ThrowIfNull(cosmosClient);
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);
        _container = cosmosClient.GetContainer(databaseName, "CartMutationLocks");
    }

    /// <inheritdoc />
    public async Task<ICartMutationLockLease> AcquireAsync(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);
        var deadline = DateTimeOffset.UtcNow + AcquisitionTimeout;
        var partitionKey = new PartitionKey(customerId);

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var now = DateTimeOffset.UtcNow;
            if (now >= deadline)
                throw new CartMutationLockUnavailableException();

            var document = new CartMutationLockDocument
            {
                Id = LockId,
                CustomerId = customerId,
                ExpiresAtUtc = now + LeaseDuration,
                TimeToLiveSeconds = (int)LeaseDuration.TotalSeconds
            };

            try
            {
                var response = await _container.CreateItemAsync(document, partitionKey, cancellationToken: cancellationToken);
                return new LockLease(_container, customerId, response.ETag, document.ExpiresAtUtc);
            }
            catch (CosmosException exception) when (exception.StatusCode == System.Net.HttpStatusCode.Conflict)
            {
                var existing = await ReadLockAsync(partitionKey, cancellationToken);
                if (existing is null)
                    continue;

                if (existing.Document.ExpiresAtUtc <= now)
                {
                    document.ExpiresAtUtc = now + LeaseDuration;
                    try
                    {
                        var response = await _container.ReplaceItemAsync(
                            document,
                            LockId,
                            partitionKey,
                            new ItemRequestOptions { IfMatchEtag = existing.ETag },
                            cancellationToken);
                        return new LockLease(_container, customerId, response.ETag, document.ExpiresAtUtc);
                    }
                    catch (CosmosException replaceException) when (
                        replaceException.StatusCode is System.Net.HttpStatusCode.PreconditionFailed or System.Net.HttpStatusCode.NotFound)
                    {
                        continue;
                    }
                }

                var remainingWait = deadline - DateTimeOffset.UtcNow;
                if (remainingWait <= TimeSpan.Zero)
                    throw new CartMutationLockUnavailableException();
                var untilExpiry = existing.Document.ExpiresAtUtc - DateTimeOffset.UtcNow;
                var delay = untilExpiry > TimeSpan.Zero
                    ? TimeSpan.FromTicks(Math.Min(RetryInterval.Ticks, Math.Min(untilExpiry.Ticks, remainingWait.Ticks)))
                    : TimeSpan.Zero;
                if (delay > TimeSpan.Zero)
                    await Task.Delay(delay, cancellationToken);
            }
        }
    }

    private async Task<LockSnapshot?> ReadLockAsync(PartitionKey partitionKey, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _container.ReadItemAsync<CartMutationLockDocument>(
                LockId,
                partitionKey,
                cancellationToken: cancellationToken);
            return new LockSnapshot(response.Resource, response.ETag);
        }
        catch (CosmosException exception) when (exception.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    private sealed record LockSnapshot(CartMutationLockDocument Document, string ETag);

    private sealed class LockLease : ICartMutationLockLease
    {
        private readonly Container _container;
        private readonly string _customerId;
        private readonly CancellationTokenSource _renewalCancellation = new();
        private readonly Task _renewalTask;
        private string _etag;
        private long _expiresAtUtcTicks;
        private Exception? _renewalFailure;
        private int _isLost;
        private int _isDisposed;

        public LockLease(Container container, string customerId, string etag, DateTimeOffset expiresAtUtc)
        {
            _container = container;
            _customerId = customerId;
            _etag = etag;
            _expiresAtUtcTicks = expiresAtUtc.UtcDateTime.Ticks;
            _renewalTask = RenewAsync();
        }

        public Task EnsureValidAsync()
        {
            if (Volatile.Read(ref _isLost) != 0)
                throw new CartMutationLockUnavailableException(_renewalFailure);
            if (DateTimeOffset.UtcNow.UtcDateTime.Ticks >= Volatile.Read(ref _expiresAtUtcTicks))
                throw new CartMutationLockUnavailableException();
            return Task.CompletedTask;
        }

        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _isDisposed, 1) != 0)
                return;

            await _renewalCancellation.CancelAsync();
            await _renewalTask;
            try
            {
                await _container.DeleteItemAsync<CartMutationLockDocument>(
                    LockId,
                    new PartitionKey(_customerId),
                    new ItemRequestOptions { IfMatchEtag = Volatile.Read(ref _etag) },
                    CancellationToken.None);
            }
            catch (CosmosException exception) when (
                exception.StatusCode is System.Net.HttpStatusCode.NotFound or System.Net.HttpStatusCode.PreconditionFailed)
            {
            }
            finally
            {
                _renewalCancellation.Dispose();
            }
        }

        private async Task RenewAsync()
        {
            try
            {
                while (true)
                {
                    await Task.Delay(RenewalInterval, _renewalCancellation.Token);
                    var expiresAtUtc = DateTimeOffset.UtcNow + LeaseDuration;
                    var document = new CartMutationLockDocument
                    {
                        Id = LockId,
                        CustomerId = _customerId,
                        ExpiresAtUtc = expiresAtUtc,
                        TimeToLiveSeconds = (int)LeaseDuration.TotalSeconds
                    };
                    var response = await _container.ReplaceItemAsync(
                        document,
                        LockId,
                        new PartitionKey(_customerId),
                        new ItemRequestOptions { IfMatchEtag = Volatile.Read(ref _etag) },
                        _renewalCancellation.Token);
                    Volatile.Write(ref _etag, response.ETag);
                    Volatile.Write(ref _expiresAtUtcTicks, expiresAtUtc.UtcDateTime.Ticks);
                }
            }
            catch (OperationCanceledException) when (_renewalCancellation.IsCancellationRequested)
            {
            }
            catch (CosmosException exception) when (
                exception.StatusCode is System.Net.HttpStatusCode.PreconditionFailed or System.Net.HttpStatusCode.NotFound)
            {
                _renewalFailure = exception;
                Volatile.Write(ref _isLost, 1);
            }
            catch (Exception exception)
            {
                _renewalFailure = exception;
                Volatile.Write(ref _isLost, 1);
            }
        }
    }

    private sealed class CartMutationLockDocument
    {
        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("customerId")]
        public string CustomerId { get; set; } = string.Empty;

        [JsonProperty("expiresAtUtc")]
        public DateTimeOffset ExpiresAtUtc { get; set; }

        [JsonProperty("ttl")]
        public int TimeToLiveSeconds { get; set; }
    }
}
