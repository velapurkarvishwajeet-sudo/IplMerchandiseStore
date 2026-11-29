using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Abstractions.Persistence;

/// <summary>A bounded page of products with a Cosmos continuation cursor.</summary>
public sealed record ProductListingPage(
    IReadOnlyList<Product> Items,
    string? ContinuationToken);
