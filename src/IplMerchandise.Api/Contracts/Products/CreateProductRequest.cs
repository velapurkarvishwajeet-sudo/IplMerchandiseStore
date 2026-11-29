using System.ComponentModel.DataAnnotations;
using IplMerchandise.Api.Contracts.Validation;

namespace IplMerchandise.Api.Contracts.Products;

/// <summary>
/// Represents the details required to create a product variant.
/// </summary>
public sealed class CreateProductVariantRequest
{
    /// <summary>
    /// Gets or sets the variant identifier.
    /// </summary>
    [Required]
    [RegularExpression(@"^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$")]
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the stock keeping unit.
    /// </summary>
    [Required]
    public string SKU { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the optional variant size.
    /// </summary>
    public string? Size { get; set; }

    /// <summary>
    /// Gets or sets the optional limited edition production size.
    /// </summary>
    [Range(1, int.MaxValue)]
    public int? EditionSize { get; set; }

    /// <summary>
    /// Gets or sets whether the variant is active.
    /// </summary>
    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Represents a request to create a merchandise product.
/// </summary>
public sealed class CreateProductRequest
{
    /// <summary>
    /// Gets or sets the franchise identifier.
    /// </summary>
    [Required]
    public string FranchiseId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the product name.
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the optional product description.
    /// </summary>
    [MaxLength(500)]
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets the optional product image URL.
    /// </summary>
    [Url]
    [MaxLength(2048)]
    public string? ImageUrl { get; set; }

    /// <summary>
    /// Gets or sets the product type.
    /// </summary>
    [Required]
    [MaxLength(50)]
    [AllowedMerchandiseProductType]
    public string ProductType { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the product price.
    /// </summary>
    [Range(typeof(decimal), "0.01", "999999999")]
    [PositiveCurrencyAmount]
    public decimal Price { get; set; }

    /// <summary>
    /// Gets or sets the product variants.
    /// </summary>
    [Required]
    [MinLength(1)]
    public List<CreateProductVariantRequest> Variants { get; set; } = [];

    /// <summary>
    /// Gets or sets whether the product is active.
    /// </summary>
    public bool IsActive { get; set; } = true;
}
