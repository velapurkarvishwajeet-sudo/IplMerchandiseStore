using System.ComponentModel.DataAnnotations;

namespace IplMerchandise.Api.Contracts.Cart;

/// <summary>
/// Represents a request to add a product variant to the cart.
/// </summary>
public sealed class AddCartItemRequest
{
    [Required]
    public string FranchiseId { get; set; } = string.Empty;

    [Required]
    public string ProductId { get; set; } = string.Empty;

    [Required]
    public string VariantId { get; set; } = string.Empty;

    [Range(1, 10)]
    public int Quantity { get; set; }
}
