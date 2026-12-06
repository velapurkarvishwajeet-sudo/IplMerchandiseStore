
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

    /// <summary>Retrieves selected product variants from one franchise inventory partition.</summary>
    async Task<IReadOnlyList<InventoryItem>> GetByProductVariantsAsync(
        string franchiseId,
        IReadOnlyCollection<(string ProductId, string VariantId)> variants,
        CancellationToken cancellationToken = default)
    {
        var inventoryItems = new List<InventoryItem>();
        foreach (var (productId, variantId) in variants)
        {
            var inventory = await GetByProductAndVariantAsync(franchiseId, productId, variantId, cancellationToken);
            if (inventory is not null)
                inventoryItems.Add(inventory);
        }
        return inventoryItems;
    }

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

    /// <summary>Retrieves a filtered page of inventory for the administrative table.</summary>
    Task<CursorListingPage<InventoryItem>> GetByFranchisePageAsync(
        string franchiseId,
        int pageSize,
        string? continuationToken,
        string? search,
        IReadOnlyCollection<string> matchingProductIds,
        IReadOnlyCollection<string> matchingVariantIds,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This repository does not support paged inventory listing.");
}
