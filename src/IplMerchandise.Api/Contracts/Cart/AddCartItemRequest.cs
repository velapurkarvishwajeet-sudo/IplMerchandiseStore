using System.ComponentModel.DataAnnotations;

namespace IplMerchandise.Api.Contracts.Cart;

/// <summary>
/// Represents a request to add a product variant to the cart.
/// </summary>
public sealed record AddCartItemRequest(
    string FranchiseId,
    string ProductId,
    string VariantId,
    [property: Range(1, 10)] int Quantity);
