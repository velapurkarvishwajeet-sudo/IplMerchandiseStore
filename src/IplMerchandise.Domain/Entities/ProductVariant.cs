namespace IplMerchandise.Domain.Entities;

/// <summary>
/// Represents a variant embedded within a product.
/// </summary>
public sealed class ProductVariant
{
    /// <summary>
    /// Gets the unique variant identifier.
    /// </summary>
    public string Id { get; private set; }

    /// <summary>
    /// Gets the stock keeping unit.
    /// </summary>
    public string SKU { get; private set; }

    /// <summary>
    /// Gets the optional product size.
    /// </summary>
    public string? Size { get; private set; }

    /// <summary>
    /// Gets the optional maximum production quantity for a limited edition.
    /// </summary>
    public int? EditionSize { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the variant is active.
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Initializes a new instance of the ProductVariant entity.
    /// </summary>
    public ProductVariant(
        string id,
        string sku,
        string? size = null,
        int? editionSize = null,
        bool isActive = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(sku);

        if (editionSize.HasValue && editionSize.Value <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(editionSize),
                "Edition size must be greater than zero.");
        }

        Id = id.Trim();
        SKU = sku.Trim();
        Size = string.IsNullOrWhiteSpace(size) ? null : size.Trim();
        EditionSize = editionSize;
        IsActive = isActive;
    }

    /// <summary>
    /// Activates the product variant.
    /// </summary>
    public void Activate()
    {
        IsActive = true;
    }

    /// <summary>
    /// Deactivates the product variant.
    /// </summary>
    public void Deactivate()
    {
        IsActive = false;
    }

    /// <summary>
    /// Updates the variant's catalogue fields.
    /// </summary>
    public void UpdateDetails(
        string sku,
        string? size,
        int? editionSize,
        bool isActive)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sku);
        if (editionSize.HasValue && editionSize.Value <= 0)
            throw new ArgumentOutOfRangeException(nameof(editionSize), "Edition size must be greater than zero.");

        SKU = sku.Trim();
        Size = string.IsNullOrWhiteSpace(size) ? null : size.Trim();
        EditionSize = editionSize;
        IsActive = isActive;
    }
}

