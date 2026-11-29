using System.ComponentModel.DataAnnotations;

namespace IplMerchandise.Api.Contracts.Cart;

/// <summary>
/// Represents a request to update a cart item's quantity.
/// </summary>
public sealed record UpdateCartItemQuantityRequest([property: Range(1, 10)] int Quantity);
