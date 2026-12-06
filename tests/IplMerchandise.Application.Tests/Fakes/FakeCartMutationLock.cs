namespace IplMerchandise.Application.Tests.Fakes;

internal sealed class FakeCartMutationLock : ICartMutationLock
{
    public Task<ICartMutationLockLease> AcquireAsync(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<ICartMutationLockLease>(new Lease());
    }

    private sealed class Lease : ICartMutationLockLease
    {
        public Task EnsureValidAsync() => Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
