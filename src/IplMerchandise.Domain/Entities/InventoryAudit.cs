using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Domain.Entities;

/// <summary>
/// Represents an immutable record of a physical inventory quantity change.
/// </summary>
public sealed class InventoryAudit
{
    /// <summary>
    /// Gets the unique audit identifier.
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
    /// Gets the physical quantity before the change.
    /// </summary>
    public int PreviousQuantity { get; private set; }

    /// <summary>
    /// Gets the physical quantity after the change.
    /// </summary>
    public int NewQuantity { get; private set; }

    /// <summary>
    /// Gets the reason for the inventory change.
    /// </summary>
    public InventoryChangeReason ChangeReason { get; private set; }

    /// <summary>
    /// Gets optional remarks about the change.
    /// </summary>
    public string? Remarks { get; private set; }

    /// <summary>
    /// Gets an optional reference identifier.
    /// </summary>
    public string? ReferenceId { get; private set; }

    /// <summary>
    /// Gets the identifier of the user who made the change.
    /// </summary>
    public string ChangedBy { get; private set; }

    /// <summary>
    /// Gets the inventory change timestamp in UTC.
    /// </summary>
    public DateTime ChangedAtUtc { get; private set; }

    /// <summary>
    /// Initializes a new immutable inventory audit record.
    /// </summary>
    public InventoryAudit(
        string id,
        string franchiseId,
        string productId,
        string variantId,
        int previousQuantity,
        int newQuantity,
        InventoryChangeReason changeReason,
        string changedBy,
        string? remarks = null,
        string? referenceId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(franchiseId);
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);
        ArgumentException.ThrowIfNullOrWhiteSpace(variantId);
        ArgumentException.ThrowIfNullOrWhiteSpace(changedBy);

        if (previousQuantity < 0)
            throw new ArgumentOutOfRangeException(nameof(previousQuantity));

        if (newQuantity < 0)
            throw new ArgumentOutOfRangeException(nameof(newQuantity));

        if (previousQuantity == newQuantity)
            throw new ArgumentException(
                "Inventory quantities must differ.");

        if (!Enum.IsDefined(changeReason))
            throw new ArgumentOutOfRangeException(nameof(changeReason));

        Id = id.Trim();
        FranchiseId = franchiseId.Trim();
        ProductId = productId.Trim();
        VariantId = variantId.Trim();
        PreviousQuantity = previousQuantity;
        NewQuantity = newQuantity;
        ChangeReason = changeReason;
        ChangedBy = changedBy.Trim();
        Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim();
        ReferenceId = string.IsNullOrWhiteSpace(referenceId)
            ? null
            : referenceId.Trim();
        ChangedAtUtc = DateTime.UtcNow;
    }
}
