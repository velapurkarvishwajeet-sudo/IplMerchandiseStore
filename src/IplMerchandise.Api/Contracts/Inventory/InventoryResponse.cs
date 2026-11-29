
using System.Text.Json.Serialization;

namespace IplMerchandise.Api.Contracts.Inventory;

/// <summary>
/// Represents inventory information for a product variant.
/// </summary>
public sealed record InventoryResponse(
    string Id,
    string FranchiseId,
    string ProductId,
    string VariantId,
    int OnHandQuantity,
    int ReservedQuantity,
    int SellableQuantity,
    DateTime UpdatedAtUtc,
    [property: JsonPropertyName("etag")] string? ETag);
