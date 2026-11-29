using System.Text.Json.Serialization;

namespace IplMerchandise.Api.Contracts.Cart;

/// <summary>
/// Represents a shopping cart response.
/// </summary>
public sealed record CartResponse(
    string Id,
    string CustomerId,
    IReadOnlyCollection<CartItemResponse> Items,
    int TotalQuantity,
    decimal TotalAmount,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    [property: JsonPropertyName("etag")] string? ETag = null);

/// <summary>Represents the result of a successful, idempotent cart mutation.</summary>
public sealed record CartMutationResponse(string Message, [property: JsonPropertyName("etag")] string? ETag);

/// <summary>
/// Represents an item in a shopping cart response.
/// </summary>
public sealed record CartItemResponse(
    string Id,
    string ProductId,
    string VariantId,
    int Quantity,
    decimal UnitPriceAtAdd,
    int AvailableQuantityAtAdd,
    decimal TotalPrice,
    decimal? CurrentUnitPrice,
    int? CurrentAvailableQuantity,
    bool IsAvailable,
    bool IsPriceChanged,
    bool IsStockChanged);
