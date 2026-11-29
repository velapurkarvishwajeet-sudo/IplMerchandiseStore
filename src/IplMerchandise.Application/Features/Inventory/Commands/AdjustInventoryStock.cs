
using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;
using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Application.Features.Inventory.Commands;

/// <summary>
/// Represents a request to adjust physical inventory stock.
/// </summary>
public sealed record AdjustInventoryStockCommand(
    string FranchiseId,
    string ProductId,
    string VariantId,
    int OnHandQuantity,
    InventoryChangeReason ChangeReason,
    string ChangedBy,
    string ExpectedETag,
    string? Remarks = null,
    string? ReferenceId = null);

/// <summary>
/// Handles physical inventory stock adjustments.
/// </summary>
public sealed class AdjustInventoryStockCommandHandler
{
    private readonly IInventoryRepository _inventoryRepository;
    private readonly IFranchiseRepository _franchiseRepository;
    private readonly IProductRepository _productRepository;

    /// <summary>
    /// Initializes a new instance of the AdjustInventoryStockCommandHandler.
    /// </summary>
    public AdjustInventoryStockCommandHandler(
        IInventoryRepository inventoryRepository,
        IFranchiseRepository franchiseRepository,
        IProductRepository productRepository)
    {
        ArgumentNullException.ThrowIfNull(inventoryRepository);
        ArgumentNullException.ThrowIfNull(franchiseRepository);
        ArgumentNullException.ThrowIfNull(productRepository);

        _inventoryRepository = inventoryRepository;
        _franchiseRepository = franchiseRepository;
        _productRepository = productRepository;
    }

    /// <summary>
    /// Adjusts inventory and records the corresponding audit.
    /// </summary>
    public async Task<string> Handle(AdjustInventoryStockCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        ArgumentException.ThrowIfNullOrWhiteSpace(command.FranchiseId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.ProductId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.VariantId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.ChangedBy);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.ExpectedETag);

        if (command.OnHandQuantity < 0)
            throw new ArgumentOutOfRangeException(
                nameof(command.OnHandQuantity),
                "On-hand quantity cannot be negative.");

        if (!Enum.IsDefined(command.ChangeReason))
        {
            throw new ArgumentOutOfRangeException(
                nameof(command.ChangeReason),
                "Invalid inventory change reason.");
        }

        var franchise = await _franchiseRepository.GetByIdAsync(
            command.FranchiseId,
            cancellationToken);

        if (franchise is null)
        {
            throw new KeyNotFoundException(
                $"Franchise '{command.FranchiseId}' was not found.");
        }

        var product = await _productRepository.GetByIdAsync(
            command.FranchiseId,
            command.ProductId,
            cancellationToken);

        if (product is null)
        {
            throw new KeyNotFoundException(
                $"Product '{command.ProductId}' was not found in franchise '{command.FranchiseId}'.");
        }

        var variant = product.Variants.FirstOrDefault(item => item.Id == command.VariantId);
        if (variant is null)
        {
            throw new KeyNotFoundException(
                $"Variant '{command.VariantId}' was not found in product '{command.ProductId}'.");
        }

        var inventoryItem =
            await _inventoryRepository.GetByProductAndVariantAsync(
                command.FranchiseId,
                command.ProductId,
                command.VariantId,
                cancellationToken);

        if (inventoryItem is null || string.IsNullOrWhiteSpace(inventoryItem.ETag))
            throw new StaleWriteException("Inventory does not exist or has no current ETag. Reload inventory before adjusting stock.");

        if (!string.Equals(NormalizeETag(inventoryItem.ETag), NormalizeETag(command.ExpectedETag), StringComparison.Ordinal))
            throw new StaleWriteException("Inventory changed after it was read. Reload it and retry with its current ETag.");

        var previousQuantity = inventoryItem.OnHandQuantity;
        var quantityDifference = command.OnHandQuantity - previousQuantity;
        if (quantityDifference == 0)
            return inventoryItem.Id;

        inventoryItem.SetEditionSize(variant.EditionSize);
        if (quantityDifference > 0)
        {
            inventoryItem.AddStock(quantityDifference);
        }
        else if (quantityDifference < 0)
        {
            inventoryItem.RemoveStock(-quantityDifference);
        }

        var audit = new InventoryAudit(
            Guid.NewGuid().ToString(),
            command.FranchiseId,
            command.ProductId,
            command.VariantId,
            previousQuantity,
            inventoryItem.OnHandQuantity,
            command.ChangeReason,
            command.ChangedBy,
            command.Remarks,
            command.ReferenceId);

        await _inventoryRepository.SaveAsync(
            inventoryItem,
            cancellationToken);

        await _inventoryRepository.AddAuditAsync(
            audit,
            cancellationToken);

        return inventoryItem.Id;
    }

    private static string NormalizeETag(string etag) => etag.Trim().Trim('"');
}
