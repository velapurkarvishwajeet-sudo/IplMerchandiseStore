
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

/// <summary>Handles paged administrative inventory retrieval.</summary>
public sealed class GetAdminInventoryPageQueryHandler(
    IInventoryRepository inventoryRepository,
    IProductRepository productRepository)
{
    /// <summary>Retrieves a filtered inventory page for one franchise.</summary>
    public async Task<CursorListingPage<InventoryItem>> Handle(
        string franchiseId,
        int pageSize,
        string? continuationToken,
        string? search,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(franchiseId);
        if (pageSize is < 1 or > 50)
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be between 1 and 50.");
        if (continuationToken?.Length > 8192)
            throw new ArgumentException("The continuation token exceeds the supported length.", nameof(continuationToken));
        if (search?.Length > 100)
            throw new ArgumentException("Search cannot exceed 100 characters.", nameof(search));

        IReadOnlyCollection<string> matchingProductIds = [];
        IReadOnlyCollection<string> matchingVariantIds = [];
        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = search.Trim();
            var products = await productRepository.GetByFranchiseAsync(
                franchiseId,
                activeOnly: false,
                cancellationToken);

            var productIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var variantIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var product in products)
            {
                if (Contains(product.Name, normalizedSearch) ||
                    Contains(product.ProductType, normalizedSearch))
                {
                    productIds.Add(product.Id);
                }

                foreach (var variant in product.Variants)
                {
                    if (Contains(variant.SKU, normalizedSearch) ||
                        Contains(variant.Size, normalizedSearch))
                    {
                        variantIds.Add(variant.Id);
                    }
                }
            }

            matchingProductIds = productIds.ToArray();
            matchingVariantIds = variantIds.ToArray();
        }

        return await inventoryRepository.GetByFranchisePageAsync(
            franchiseId,
            pageSize,
            continuationToken,
            search,
            matchingProductIds,
            matchingVariantIds,
            cancellationToken);
    }

    private static bool Contains(string? value, string search) =>
        value?.Contains(search, StringComparison.OrdinalIgnoreCase) == true;
}
