
using System.ComponentModel.DataAnnotations;
using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Api.Contracts.Inventory;

/// <summary>
/// Represents a request to adjust stock for a product variant.
/// </summary>
public sealed class AdjustInventoryStockRequest
{
    /// <summary>
    /// Gets or sets the franchise identifier.
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string FranchiseId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the product identifier.
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string ProductId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the product variant identifier.
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string VariantId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the signed quantity change. Positive adds stock; negative removes stock.
    /// </summary>
    [Range(-1000000, 1000000)]
    public int QuantityChange { get; set; }

    /// <summary>
    /// Gets or sets the reason for the stock adjustment.
    /// </summary>
    [EnumDataType(typeof(InventoryChangeReason))]
    public InventoryChangeReason ChangeReason { get; set; }

    /// <summary>
    /// Gets or sets optional remarks for the adjustment.
    /// </summary>
    [MaxLength(500)]
    public string? Remarks { get; set; }

    /// <summary>
    /// Gets or sets an optional reference identifier.
    /// </summary>
    [MaxLength(100)]
    public string? ReferenceId { get; set; }
}
