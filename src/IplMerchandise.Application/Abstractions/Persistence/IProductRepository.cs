
using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Abstractions.Persistence;

/// <summary>
/// Defines persistence operations for merchandise products.
/// </summary>
public interface IProductRepository
{
    /// <summary>
    /// Adds a new product to the persistence store.
    /// </summary>
    Task AddAsync(
        Product product,
        CancellationToken cancellationToken = default);

    /// <summary>Saves a product using its ETag to prevent stale overwrites.</summary>
    Task SaveAsync(
        Product product,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This repository does not support product updates.");

    /// <summary>
    /// Retrieves a product by its identifier within a franchise.
    /// </summary>
    Task<Product?> GetByIdAsync(
        string franchiseId,
        string productId,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves specified products in one franchise partition.</summary>
    async Task<IReadOnlyList<Product>> GetByIdsAsync(
        string franchiseId,
        IReadOnlyCollection<string> productIds,
        CancellationToken cancellationToken = default)
    {
        var products = new List<Product>();
        foreach (var productId in productIds)
        {
            var product = await GetByIdAsync(franchiseId, productId, cancellationToken);
            if (product is not null)
                products.Add(product);
        }
        return products;
    }

    /// <summary>
    /// Retrieves products across all franchises or within one franchise, optionally filtering to active products.
    /// </summary>
    Task<IReadOnlyList<Product>> GetByFranchiseAsync(
        string? franchiseId,
        bool activeOnly = false,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves a bounded page using a stable Cosmos continuation token.</summary>
    Task<ProductListingPage> GetPageAsync(
        string? franchiseId,
        string? productType,
        string? search,
        int pageSize,
        string? continuationToken,
        bool activeOnly = true,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This repository does not support paged product listing.");

    /// <summary>Retrieves a filtered page for the administrative product table.</summary>
    Task<ProductListingPage> GetAdminPageAsync(
        int pageSize,
        string? continuationToken,
        string? search,
        string? productType,
        string? franchiseId,
        bool? isActive,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("This repository does not support paged administrative product listing.");
}
