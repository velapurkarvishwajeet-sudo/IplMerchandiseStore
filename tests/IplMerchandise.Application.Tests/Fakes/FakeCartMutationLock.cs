using IplMerchandise.Application.Abstractions.Persistence;

namespace IplMerchandise.Application.Tests.Fakes;

internal sealed class FakeCartMutationLock : ICartMutationLock
{
    public List<string> AcquiredCustomers { get; } = [];
    public int ReleaseCount { get; private set; }

    public Task<IAsyncDisposable> AcquireAsync(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        AcquiredCustomers.Add(customerId);
        return Task.FromResult<IAsyncDisposable>(new Lease(() => ReleaseCount++));
    }

    private sealed class Lease(Action onDispose) : IAsyncDisposable
    {
        public ValueTask DisposeAsync()
        {
            onDispose();
            return ValueTask.CompletedTask;
        }
    }
}
