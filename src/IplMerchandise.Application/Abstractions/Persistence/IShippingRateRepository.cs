using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Abstractions.Persistence;

/// <summary>Defines persistence operations for flat shipping rates.</summary>
public interface IShippingRateRepository
{
    /// <summary>Creates a shipping rate.</summary>
    Task AddAsync(ShippingRate rate, CancellationToken cancellationToken = default);

    /// <summary>Saves changes to a shipping rate.</summary>
    Task SaveAsync(ShippingRate rate, CancellationToken cancellationToken = default);

    /// <summary>Gets an active or inactive shipping rate by state code.</summary>
    Task<ShippingRate?> GetByStateCodeAsync(string stateCode, CancellationToken cancellationToken = default);

    /// <summary>Lists shipping rates, optionally active only.</summary>
    Task<IReadOnlyList<ShippingRate>> GetAllAsync(bool activeOnly = false, CancellationToken cancellationToken = default);
}
