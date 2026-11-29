using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Api.Contracts.Products;

/// <summary>A bounded page of catalogue products and the cursor for the next page.</summary>
public sealed record ProductListingResponse(
    IReadOnlyList<ProductResponse> Items,
    string? ContinuationToken);
