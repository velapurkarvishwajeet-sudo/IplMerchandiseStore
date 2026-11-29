
using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Features.Products.Queries;

/// <summary>
/// Represents a request to retrieve products across all franchises or within one franchise.
/// </summary>
public sealed record GetProductsQuery(string? FranchiseId = null, bool ActiveOnly = false);

/// <summary>
/// Handles product retrieval queries.
/// </summary>
public sealed class GetProductsQueryHandler
{
    private readonly IProductRepository _productRepository;

    /// <summary>
    /// Initializes a new instance of the GetProductsQueryHandler.
    /// </summary>
    public GetProductsQueryHandler(IProductRepository productRepository)
    {
        ArgumentNullException.ThrowIfNull(productRepository);
        _productRepository = productRepository;
    }

    /// <summary>
    /// Retrieves products, optionally filtered to one franchise.
    /// </summary>
    public Task<IReadOnlyList<Product>> Handle(GetProductsQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        return _productRepository.GetByFranchiseAsync(
            query.FranchiseId,
            query.ActiveOnly,
            cancellationToken);
    }

    /// <summary>Retrieves a bounded page of products with catalogue filters.</summary>
    public Task<ProductListingPage> HandlePage(
        string? franchiseId,
        string? productType,
        string? search,
        int pageSize,
        string? continuationToken,
        bool activeOnly = true,
        CancellationToken cancellationToken = default)
    {
        return _productRepository.GetPageAsync(
            franchiseId,
            productType,
            search,
            pageSize,
            continuationToken,
            activeOnly,
            cancellationToken);
    }

    /// <summary>Retrieves a filtered page for the administrative product table.</summary>
    public Task<ProductListingPage> HandleAdminPage(
        int pageSize,
        string? continuationToken,
        string? search,
        string? productType,
        string? franchiseId,
        bool? isActive,
        CancellationToken cancellationToken = default)
    {
        if (pageSize is < 1 or > 50)
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be between 1 and 50.");

        return _productRepository.GetAdminPageAsync(
            pageSize,
            continuationToken,
            search,
            productType,
            franchiseId,
            isActive,
            cancellationToken);
    }
}
