namespace IplMerchandise.Domain.Entities;

/// <summary>
/// Represents inventory quantities for a product variant within a franchise.
/// </summary>
public sealed class InventoryItem
{
    /// <summary>
    /// Gets the unique inventory identifier.
    /// </summary>
    public string Id { get; private set; }

    /// <summary>
    /// Gets the franchise identifier.
    /// </summary>
    public string FranchiseId { get; private set; }

    /// <summary>
    /// Gets the product identifier.
    /// </summary>
    public string ProductId { get; private set; }

    /// <summary>
    /// Gets the product variant identifier.
    /// </summary>
    public string VariantId { get; private set; }

    /// <summary>
    /// Gets the physical quantity available in stock.
    /// </summary>
    public int OnHandQuantity { get; private set; }

    /// <summary>
    /// Gets the quantity reserved for pending orders.
    /// </summary>
    public int ReservedQuantity { get; private set; }

    /// <summary>
    /// Gets the quantity currently available for sale.
    /// </summary>
    public int SellableQuantity => OnHandQuantity - ReservedQuantity;

    /// <summary>Gets the maximum lifetime production quantity for limited-edition inventory.</summary>
    public int? EditionSize { get; private set; }

    /// <summary>Gets the quantity ever produced for this inventory item.</summary>
    public int TotalProducedQuantity { get; private set; }

    /// <summary>Gets the Cosmos DB ETag used for conditional updates.</summary>
    public string? ETag { get; private set; }

    /// <summary>
    /// Gets the last inventory update timestamp in UTC.
    /// </summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>
    /// Initializes a new instance of the InventoryItem entity.
    /// </summary>
    public InventoryItem(
        string id,
        string franchiseId,
        string productId,
        string variantId,
        int onHandQuantity,
        int reservedQuantity = 0,
        int? editionSize = null,
        int? totalProducedQuantity = null,
        string? etag = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(franchiseId);
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);
        ArgumentException.ThrowIfNullOrWhiteSpace(variantId);

        if (onHandQuantity < 0)
            throw new ArgumentOutOfRangeException(nameof(onHandQuantity));

        if (reservedQuantity < 0 || reservedQuantity > onHandQuantity)
            throw new ArgumentOutOfRangeException(nameof(reservedQuantity));

        if (editionSize is <= 0)
            throw new ArgumentOutOfRangeException(nameof(editionSize));

        var producedQuantity = totalProducedQuantity ?? onHandQuantity;
        if (producedQuantity < onHandQuantity || producedQuantity < 0 ||
            (editionSize.HasValue && producedQuantity > editionSize.Value))
            throw new ArgumentOutOfRangeException(nameof(totalProducedQuantity));

        Id = id.Trim();
        FranchiseId = franchiseId.Trim();
        ProductId = productId.Trim();
        VariantId = variantId.Trim();
        OnHandQuantity = onHandQuantity;
        ReservedQuantity = reservedQuantity;
        EditionSize = editionSize;
        TotalProducedQuantity = producedQuantity;
        ETag = etag;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>Sets or removes the lifetime production limit for this variant.</summary>
    public void SetEditionSize(int? editionSize)
    {
        if (editionSize is <= 0)
            throw new ArgumentOutOfRangeException(nameof(editionSize));
        if (editionSize.HasValue && TotalProducedQuantity > editionSize.Value)
            throw new InvalidOperationException("The edition size cannot be lower than the quantity already produced.");

        EditionSize = editionSize;
    }

    /// <summary>Updates the ETag returned by Cosmos DB after a successful write.</summary>
    public void SetETag(string? etag) => ETag = etag;

    /// <summary>
    /// Adds physical stock to inventory and records lifetime production.
    /// </summary>
    public void AddStock(int quantity)
    {
        ValidatePositiveQuantity(quantity);

        if (EditionSize.HasValue && quantity > EditionSize.Value - TotalProducedQuantity)
            throw new InvalidOperationException("The limited-edition production quantity cannot exceed its edition size.");

        OnHandQuantity = checked(OnHandQuantity + quantity);
        TotalProducedQuantity = checked(TotalProducedQuantity + quantity);
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Removes physical stock when it is not reserved.
    /// </summary>
    public void RemoveStock(int quantity)
    {
        ValidatePositiveQuantity(quantity);

        if (quantity > SellableQuantity)
            throw new InvalidOperationException(
                "Cannot remove more stock than the sellable quantity.");

        OnHandQuantity -= quantity;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Reserves stock for an order.
    /// </summary>
    public void ReserveStock(int quantity)
    {
        ValidatePositiveQuantity(quantity);

        if (quantity > SellableQuantity)
            throw new InvalidOperationException(
                "Insufficient sellable inventory.");

        ReservedQuantity += quantity;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Releases previously reserved stock.
    /// </summary>
    public void ReleaseReservation(int quantity)
    {
        ValidatePositiveQuantity(quantity);

        if (quantity > ReservedQuantity)
            throw new InvalidOperationException(
                "Cannot release more stock than the reserved quantity.");

        ReservedQuantity -= quantity;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    /// <summary>
    /// Commits reserved stock by reducing physical and reserved quantities.
    /// </summary>
    public void RestoreCommittedStock(int quantity)
    {
        ValidatePositiveQuantity(quantity);
        OnHandQuantity = checked(OnHandQuantity + quantity);
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void CommitReservation(int quantity)
    {
        ValidatePositiveQuantity(quantity);

        if (quantity > ReservedQuantity)
            throw new InvalidOperationException(
                "Cannot commit more stock than the reserved quantity.");

        OnHandQuantity -= quantity;
        ReservedQuantity -= quantity;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    private static void ValidatePositiveQuantity(int quantity)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(quantity),
                "Quantity must be greater than zero.");
    }
}
