using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Features.ShippingRates.Queries;

/// <summary>Requests a shipping rate by state code.</summary>
public sealed record GetShippingRateQuery(string StateCode);

/// <summary>Handles shipping rate lookup.</summary>
public sealed class GetShippingRateQueryHandler(IShippingRateRepository repository)
{
    /// <summary>Gets an active shipping rate by state code.</summary>
    public async Task<ShippingRate?> Handle(GetShippingRateQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentException.ThrowIfNullOrWhiteSpace(query.StateCode);
        var rate = await repository.GetByStateCodeAsync(query.StateCode, cancellationToken);
        return rate is { IsActive: true } ? rate : null;
    }
}

/// <summary>Requests shipping rates.</summary>
public sealed record ListShippingRatesQuery(bool ActiveOnly = false);

/// <summary>Handles shipping rate listing.</summary>
public sealed class ListShippingRatesQueryHandler(IShippingRateRepository repository)
{
    /// <summary>Lists shipping rates.</summary>
    public async Task<IReadOnlyList<ShippingRate>> Handle(ListShippingRatesQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        return await repository.GetAllAsync(query.ActiveOnly, cancellationToken);
    }
}
