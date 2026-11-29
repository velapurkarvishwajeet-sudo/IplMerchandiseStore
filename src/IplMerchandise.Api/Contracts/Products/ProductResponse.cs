using System.Text.Json.Serialization;

namespace IplMerchandise.Api.Contracts.Products;

/// <summary>
/// Represents a product variant in an API response.
/// </summary>
public sealed record ProductVariantResponse(
    string Id,
    string SKU,
    string? Size,
    int? EditionSize,
    bool IsActive,
    int? AvailableQuantity = null,
    string? StockStatus = null,
    bool? IsAvailable = null);

/// <summary>
/// Represents a merchandise product API response.
/// </summary>
public sealed record ProductResponse(
    string Id,
    string FranchiseId,
    string Name,
    string? Description,
    string ProductType,
    IReadOnlyCollection<ProductVariantResponse> Variants,
    decimal Price,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    string? ImageUrl = null,
    [property: JsonPropertyName("etag")] string? ETag = null);
