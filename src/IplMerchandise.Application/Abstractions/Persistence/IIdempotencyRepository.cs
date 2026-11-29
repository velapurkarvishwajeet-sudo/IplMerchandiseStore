using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Abstractions.Persistence;

/// <summary>Defines durable idempotency persistence operations.</summary>
public interface IIdempotencyRepository
{
    /// <summary>Atomically creates a processing idempotency record.</summary>
    Task<bool> CreateAsync(IdempotencyRecord record, CancellationToken cancellationToken = default);

    /// <summary>Gets an idempotency record for a customer and key.</summary>
    Task<IdempotencyRecord?> GetAsync(string customerId, string idempotencyKey, CancellationToken cancellationToken = default);

    /// <summary>Saves an idempotency state transition.</summary>
    Task SaveAsync(IdempotencyRecord record, CancellationToken cancellationToken = default);

    /// <summary>Lists failed idempotency records requiring reconciliation.</summary>
    Task<IReadOnlyList<IdempotencyRecord>> GetFailedAsync(CancellationToken cancellationToken = default);

    /// <summary>Lists processing or failed idempotency records requiring recovery.</summary>
    Task<IReadOnlyList<IdempotencyRecord>> GetIncompleteAsync(CancellationToken cancellationToken = default);
}
