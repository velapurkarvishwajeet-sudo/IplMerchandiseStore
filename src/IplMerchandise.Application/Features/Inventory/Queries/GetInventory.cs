
using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Features.Inventory.Queries;

/// <summary>
/// Represents a request to retrieve inventory for a franchise.
/// </summary>
public sealed record GetInventoryQuery(string FranchiseId);

/// <summary>
/// Handles inventory retrieval queries.
/// </summary>
public sealed class GetInventoryQueryHandler
{
    private readonly IInventoryRepository _inventoryRepository;

    /// <summary>
    /// Initializes a new instance of the GetInventoryQueryHandler.
    /// </summary>
    public GetInventoryQueryHandler(
        IInventoryRepository inventoryRepository)
    {
        ArgumentNullException.ThrowIfNull(inventoryRepository);
        _inventoryRepository = inventoryRepository;
    }

    /// <summary>
    /// Retrieves inventory items for the specified franchise.
    /// </summary>
    public Task<IReadOnlyList<InventoryItem>> Handle(
        GetInventoryQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentException.ThrowIfNullOrWhiteSpace(query.FranchiseId);

        return _inventoryRepository.GetByFranchiseAsync(
            query.FranchiseId,
            cancellationToken);
    }
}
