using System.Collections.Concurrent;

namespace IplMerchandise.Application.Tests.Fakes;

internal sealed class FakeIdempotencyRepository : IIdempotencyRepository
{
    private readonly ConcurrentDictionary<(string CustomerId, string Key), IdempotencyRecord> _records = new();

    public Task<bool> CreateAsync(IdempotencyRecord record, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_records.TryAdd((record.CustomerId, record.IdempotencyKey), record));
    }

    public Task<IdempotencyRecord?> GetAsync(string customerId, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _records.TryGetValue((customerId, idempotencyKey), out var record);
        return Task.FromResult(record);
    }

    public Task SaveAsync(IdempotencyRecord record, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _records[(record.CustomerId, record.IdempotencyKey)] = record;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<IdempotencyRecord>> GetFailedAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<IdempotencyRecord> records = _records.Values
            .Where(record => record.Operation == IdempotencyOperation.Checkout && record.Status == IdempotencyStatus.Failed)
            .ToArray();
        return Task.FromResult(records);
    }

    public Task<IReadOnlyList<IdempotencyRecord>> GetIncompleteAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<IdempotencyRecord> records = _records.Values
            .Where(record => record.Operation == IdempotencyOperation.Checkout && record.Status != IdempotencyStatus.Completed)
            .ToArray();
        return Task.FromResult(records);
    }
}
