using System.ComponentModel.DataAnnotations;
using IplMerchandise.Api.Contracts.Validation;

namespace IplMerchandise.Api.Contracts.Products;

/// <summary>Represents a complete administrative product update.</summary>
public sealed class UpdateProductRequest
{
    /// <summary>Gets or sets the product name.</summary>
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the optional product description.</summary>
    [MaxLength(500)]
    public string? Description { get; set; }

    /// <summary>Gets or sets the optional product image URL.</summary>
    [Url, MaxLength(2048)]
    public string? ImageUrl { get; set; }

    /// <summary>Gets or sets the product type.</summary>
    [Required, MaxLength(50)]
    public string ProductType { get; set; } = string.Empty;

    /// <summary>Gets or sets the product price.</summary>
    [Range(typeof(decimal), "0.01", "999999999")]
    [PositiveCurrencyAmount]
    public decimal Price { get; set; }

    /// <summary>Gets or sets the product variants; existing variants cannot be removed.</summary>
    [Required, MinLength(1)]
    public List<CreateProductVariantRequest> Variants { get; set; } = [];

    /// <summary>Gets or sets whether the product is active.</summary>
    public bool IsActive { get; set; } = true;
}
