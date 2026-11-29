using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Abstractions.Persistence;

/// <summary>Defines persistence operations for product price audits.</summary>
public interface IPriceAuditRepository
{
    /// <summary>Adds an immutable price audit record.</summary>
    Task AddAsync(PriceAudit audit, CancellationToken cancellationToken = default);
}
