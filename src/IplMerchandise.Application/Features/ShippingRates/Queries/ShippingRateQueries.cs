using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;
using System.Globalization;
using System.Text;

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

    /// <summary>Lists a filtered page for the administrative shipping rates table.</summary>
    public async Task<CursorListingPage<ShippingRate>> HandleAdminPage(
        int pageSize,
        string? continuationToken,
        string? search,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        if (pageSize is < 1 or > 50)
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be between 1 and 50.");
        if (continuationToken?.Length > 128)
            throw new ArgumentException("The continuation token exceeds the supported length.", nameof(continuationToken));
        if (search?.Length > 100)
            throw new ArgumentException("Search cannot exceed 100 characters.", nameof(search));

        var rates = await repository.GetAllAsync(activeOnly: false, cancellationToken);
        IEnumerable<ShippingRate> filtered = rates;
        if (isActive.HasValue)
            filtered = filtered.Where(rate => rate.IsActive == isActive.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = search.Trim();
            filtered = filtered.Where(rate =>
                rate.StateCode.Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase) ||
                (rate.StateName ?? string.Empty).Contains(normalizedSearch, StringComparison.OrdinalIgnoreCase));
        }

        var offset = DecodeOffset(continuationToken);
        var results = filtered
            .OrderBy(rate => rate.StateName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(rate => rate.StateCode, StringComparer.OrdinalIgnoreCase)
            .Skip(offset)
            .Take(pageSize + 1)
            .ToArray();

        var hasMore = results.Length > pageSize;
        var items = hasMore ? results[..pageSize] : results;
        var nextToken = hasMore ? EncodeOffset(offset + items.Length) : null;
        return new CursorListingPage<ShippingRate>(items, nextToken);
    }

    private static int DecodeOffset(string? continuationToken)
    {
        if (string.IsNullOrWhiteSpace(continuationToken))
            return 0;

        try
        {
            var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(continuationToken));
            if (int.TryParse(decoded, NumberStyles.None, CultureInfo.InvariantCulture, out var offset) &&
                offset >= 0)
            {
                return offset;
            }
        }
        catch (FormatException)
        {
            throw new ArgumentException("The continuation token is invalid.", nameof(continuationToken));
        }

        throw new ArgumentException("The continuation token is invalid.", nameof(continuationToken));
    }

    private static string EncodeOffset(int offset) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(offset.ToString(CultureInfo.InvariantCulture)));
}
