using System.ComponentModel.DataAnnotations;

namespace IplMerchandise.Api.Contracts.Cart;

/// <summary>
/// Represents a request to update a cart item's quantity.
/// </summary>
public sealed class UpdateCartItemQuantityRequest
{
    [Range(1, 10)]
    public int Quantity { get; set; }
}
