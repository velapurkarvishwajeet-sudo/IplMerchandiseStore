using IplMerchandise.Application.Abstractions.Persistence;
using Microsoft.Azure.Cosmos;
using Newtonsoft.Json;

namespace IplMerchandise.Infrastructure.Repositories;

/// <summary>
/// Acquires customer-scoped cart locks using expiring Cosmos DB documents.
/// </summary>
public sealed class CosmosCartMutationLock : ICartMutationLock
{
    private const string LockId = "cart-mutation";
    private static readonly TimeSpan LeaseDuration = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan RetryInterval = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan AcquisitionTimeout = LeaseDuration + RetryInterval;

    private readonly Container _container;

    public CosmosCartMutationLock(CosmosClient cosmosClient, string databaseName)
    {
        ArgumentNullException.ThrowIfNull(cosmosClient);
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseName);

        _container = cosmosClient.GetContainer(databaseName, "CartMutationLocks");
    }

    public async Task<IAsyncDisposable> AcquireAsync(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(customerId);

        var acquisitionDeadline = DateTimeOffset.UtcNow + AcquisitionTimeout;
        var partitionKey = new PartitionKey(customerId);

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var now = DateTimeOffset.UtcNow;
            if (now >= acquisitionDeadline)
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
                var response = await _container.CreateItemAsync(
                    document,
                    partitionKey,
                    cancellationToken: cancellationToken);
                return new LockLease(_container, customerId, response.ETag);
            }
            catch (CosmosException exception) when (exception.StatusCode == System.Net.HttpStatusCode.Conflict)
            {
                var existing = await ReadLockAsync(customerId, partitionKey, cancellationToken);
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
                        return new LockLease(_container, customerId, response.ETag);
                    }
                    catch (CosmosException replaceException) when (
                        replaceException.StatusCode is System.Net.HttpStatusCode.PreconditionFailed or System.Net.HttpStatusCode.NotFound)
                    {
                        continue;
                    }
                }

                var remainingWait = acquisitionDeadline - DateTimeOffset.UtcNow;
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

    private async Task<LockSnapshot?> ReadLockAsync(
        string customerId,
        PartitionKey partitionKey,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await _container.ReadItemAsync<CartMutationLockDocument>(
                LockId,
                partitionKey,
                cancellationToken: cancellationToken);
            return new LockSnapshot(response.Resource, response.ETag);
        }
        catch (CosmosException exception) when (
            exception.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    private sealed record LockSnapshot(CartMutationLockDocument Document, string ETag);

    private sealed class LockLease(
        Container container,
        string customerId,
        string etag) : IAsyncDisposable
    {
        private int _isDisposed;

        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _isDisposed, 1) != 0)
                return;

            try
            {
                await container.DeleteItemAsync<CartMutationLockDocument>(
                    LockId,
                    new PartitionKey(customerId),
                    new ItemRequestOptions { IfMatchEtag = etag },
                    CancellationToken.None);
            }
            catch (CosmosException exception) when (
                exception.StatusCode is System.Net.HttpStatusCode.NotFound or System.Net.HttpStatusCode.PreconditionFailed)
            {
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
