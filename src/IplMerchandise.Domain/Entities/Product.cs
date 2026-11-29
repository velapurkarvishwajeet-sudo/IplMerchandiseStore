namespace IplMerchandise.Domain.Entities;

/// <summary>
/// Represents a merchandise product belonging to an IPL franchise.
/// </summary>
public sealed class Product
{
    private readonly List<ProductVariant> _variants = [];

    /// <summary>
    /// Gets the unique product identifier.
    /// </summary>
    public string Id { get; private set; }

    /// <summary>
    /// Gets the owning franchise identifier.
    /// </summary>
    public string FranchiseId { get; private set; }

    /// <summary>
    /// Gets the product display name.
    /// </summary>
    public string Name { get; private set; }

    /// <summary>
    /// Gets the optional product description.
    /// </summary>
    public string? Description { get; private set; }

    /// <summary>
    /// Gets the optional product image URL.
    /// </summary>
    public string? ImageUrl { get; private set; }

    /// <summary>
    /// Gets the product type.
    /// </summary>
    public string ProductType { get; private set; }

    /// <summary>
    /// Gets the product variants.
    /// </summary>
    public IReadOnlyCollection<ProductVariant> Variants => _variants.AsReadOnly();

    /// <summary>
    /// Gets the product price in INR.
    /// </summary>
    public decimal Price { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the product is active.
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Gets the product creation timestamp in UTC.
    /// </summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>
    /// Gets the last product update timestamp in UTC.
    /// </summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>Gets the Cosmos DB ETag used to reject stale writes.</summary>
    public string? ETag { get; private set; }

    /// <summary>
    /// Initializes a new instance of the Product entity.
    /// </summary>
    public Product(
        string id,
        string franchiseId,
        string name,
        string? description,
        string productType,
        IEnumerable<ProductVariant> variants,
        decimal price,
        bool isActive = true,
        string? imageUrl = null,
        string? etag = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(franchiseId);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(productType);
        ArgumentNullException.ThrowIfNull(variants);

        if (price <= 0 || decimal.Round(price, 2) != price)
        {
            throw new ArgumentOutOfRangeException(
                nameof(price),
                "Product price must be greater than zero and have at most two decimal places.");
        }

        var variantList = variants.ToList();

        if (variantList.Count == 0)
        {
            throw new ArgumentException(
                "A product must have at least one variant.",
                nameof(variants));
        }

        if (variantList.Any(variant => variant is null))
        {
            throw new ArgumentException(
                "Product variants cannot contain null values.",
                nameof(variants));
        }

        ValidateUniqueVariants(variantList);

        Id = id.Trim();
        FranchiseId = franchiseId.Trim();
        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description)
            ? null
            : description.Trim();
        ImageUrl = NormalizeImageUrl(imageUrl);
        ProductType = productType.Trim();
        Price = price;
        IsActive = isActive;

        _variants.AddRange(variantList);

        CreatedAtUtc = DateTime.UtcNow;
        UpdatedAtUtc = CreatedAtUtc;
        ETag = etag;
    }

    /// <summary>
    /// Updates the product's descriptive information.
    /// </summary>
    public void UpdateDetails(
        string name,
        string? description,
        string productType)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(productType);

        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description)
            ? null
            : description.Trim();
        ProductType = productType.Trim();

        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Updates catalogue fields and reconciles variants without removing their history.
    /// </summary>
    public void UpdateForAdmin(
        string name,
        string? description,
        string? imageUrl,
        string productType,
        decimal price,
        bool isActive,
        IEnumerable<ProductVariant> variants)
    {
        ArgumentNullException.ThrowIfNull(variants);
        var updatedVariants = variants.ToList();
        if (updatedVariants.Count == 0 || updatedVariants.Any(variant => variant is null))
            throw new ArgumentException("A product must retain at least one variant.", nameof(variants));

        ValidateUniqueVariants(updatedVariants);
        var updatedVariantIds = updatedVariants
            .Select(variant => variant.Id)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (_variants.Any(variant => !updatedVariantIds.Contains(variant.Id)))
            throw new ArgumentException(
                "Existing variants cannot be removed; deactivate variants that are no longer sold.",
                nameof(variants));

        UpdateDetails(name, description, productType);
        ImageUrl = NormalizeImageUrl(imageUrl);
        UpdatePrice(price);
        IsActive = isActive;

        foreach (var updatedVariant in updatedVariants)
        {
            var existingVariant = _variants.FirstOrDefault(
                variant => variant.Id.Equals(updatedVariant.Id, StringComparison.OrdinalIgnoreCase));
            if (existingVariant is null)
            {
                _variants.Add(updatedVariant);
                continue;
            }

            existingVariant.UpdateDetails(
                updatedVariant.SKU,
                updatedVariant.Size,
                updatedVariant.EditionSize,
                updatedVariant.IsActive);
        }

        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Updates the ETag returned after a successful Cosmos write.</summary>
    public void SetETag(string? etag) => ETag = etag;

    /// <summary>
    /// Updates the product price.
    /// </summary>
    public void UpdatePrice(decimal price)
    {
        if (price <= 0 || decimal.Round(price, 2) != price)
        {
            throw new ArgumentOutOfRangeException(
                nameof(price),
                "Product price must be greater than zero and have at most two decimal places.");
        }

        Price = price;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Adds a new variant to the product.
    /// </summary>
    public void AddVariant(ProductVariant variant)
    {
        ArgumentNullException.ThrowIfNull(variant);

        if (_variants.Any(existing =>
            existing.Id.Equals(variant.Id, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                "A variant with the same identifier already exists.");
        }

        if (_variants.Any(existing =>
            existing.SKU.Equals(variant.SKU, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                "A variant with the same SKU already exists.");
        }

        _variants.Add(variant);
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Activates an existing product variant.
    /// </summary>
    public void ActivateVariant(string variantId)
    {
        var variant = GetVariant(variantId);
        variant.Activate();

        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Deactivates an existing product variant.
    /// </summary>
    public void DeactivateVariant(string variantId)
    {
        var variant = GetVariant(variantId);
        variant.Deactivate();

        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Activates the product.
    /// </summary>
    public void Activate()
    {
        IsActive = true;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Deactivates the product.
    /// </summary>
    public void Deactivate()
    {
        IsActive = false;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    private static string? NormalizeImageUrl(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
            return null;

        var normalized = imageUrl.Trim();
        if (!Uri.TryCreate(normalized, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException("Product image URL must be an absolute HTTP or HTTPS URL.", nameof(imageUrl));
        }

        return normalized;
    }

    private ProductVariant GetVariant(string variantId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(variantId);

        return _variants.FirstOrDefault(variant =>
            variant.Id.Equals(
                variantId.Trim(),
                StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException(
                "The specified product variant does not exist.");
    }

    private static void ValidateUniqueVariants(
        IReadOnlyCollection<ProductVariant> variants)
    {
        var duplicateIds = variants
            .GroupBy(variant => variant.Id, StringComparer.OrdinalIgnoreCase)
            .Any(group => group.Count() > 1);

        if (duplicateIds)
        {
            throw new ArgumentException(
                "Product variant identifiers must be unique.",
                nameof(variants));
        }

        var duplicateSkus = variants
            .GroupBy(variant => variant.SKU, StringComparer.OrdinalIgnoreCase)
            .Any(group => group.Count() > 1);

        if (duplicateSkus)
        {
            throw new ArgumentException(
                "Product variant SKUs must be unique within a product.",
                nameof(variants));
        }
    }
}

