using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Domain.Entities;

/// <summary>
/// Represents an immutable product or variant price change.
/// </summary>
public sealed class PriceAudit
{
    /// <summary>Gets the audit identifier.</summary>
    public string Id { get; }

    /// <summary>Gets the franchise identifier.</summary>
    public string FranchiseId { get; }

    /// <summary>Gets the product identifier.</summary>
    public string ProductId { get; }

    /// <summary>Gets the optional variant identifier.</summary>
    public string? VariantId { get; }

    /// <summary>Gets the previous price.</summary>
    public decimal PreviousPrice { get; }

    /// <summary>Gets the new price.</summary>
    public decimal NewPrice { get; }

    /// <summary>Gets the change reason.</summary>
    public PriceChangeReason ChangeReason { get; }

    /// <summary>Gets the optional change actor.</summary>
    public string? ChangedBy { get; }

    /// <summary>Gets the change timestamp in UTC.</summary>
    public DateTime ChangedAtUtc { get; }

    /// <summary>Initializes an immutable price audit record.</summary>
    public PriceAudit(string franchiseId, string productId, decimal previousPrice, decimal newPrice, PriceChangeReason changeReason, string? variantId = null, string? changedBy = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(franchiseId);
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);
        if (previousPrice <= 0 || newPrice <= 0) throw new ArgumentOutOfRangeException("Price", "Prices must be greater than zero.");
        if (!Enum.IsDefined(changeReason)) throw new ArgumentOutOfRangeException(nameof(changeReason));

        Id = Guid.NewGuid().ToString();
        FranchiseId = franchiseId.Trim();
        ProductId = productId.Trim();
        VariantId = string.IsNullOrWhiteSpace(variantId) ? null : variantId.Trim();
        PreviousPrice = previousPrice;
        NewPrice = newPrice;
        ChangeReason = changeReason;
        ChangedBy = string.IsNullOrWhiteSpace(changedBy) ? null : changedBy.Trim();
        ChangedAtUtc = DateTime.UtcNow;
    }
}
