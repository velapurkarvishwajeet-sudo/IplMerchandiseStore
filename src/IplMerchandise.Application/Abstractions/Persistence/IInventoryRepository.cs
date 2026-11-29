
using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Abstractions.Persistence;

/// <summary>
/// Defines persistence operations for inventory and inventory audits.
/// </summary>
public interface IInventoryRepository
{
    /// <summary>
    /// Retrieves inventory for a specific product variant.
    /// </summary>
    Task<InventoryItem?> GetByProductAndVariantAsync(
        string franchiseId,
        string productId,
        string variantId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves an inventory item.
    /// </summary>
    Task SaveAsync(
        InventoryItem inventoryItem,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds an inventory audit record.
    /// </summary>
    Task AddAuditAsync(
        InventoryAudit audit,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves inventory items belonging to a franchise.
    /// </summary>
    Task<IReadOnlyList<InventoryItem>> GetByFranchiseAsync(
        string franchiseId,
        CancellationToken cancellationToken = default);
}
