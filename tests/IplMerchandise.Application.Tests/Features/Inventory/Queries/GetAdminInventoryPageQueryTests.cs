using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Application.Features.Inventory.Queries;
using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Tests.Features.Inventory.Queries;

public sealed class GetAdminInventoryPageQueryTests
{
    [Fact]
    public async Task Handle_ShouldResolveVariantSearchBeforePagingInventory()
    {
        var product = new Product(
            "product-1",
            "franchise-1",
            "Home Jersey",
            null,
            "Jersey",
            [new ProductVariant("variant-1", "CSK-HOME-M", "M")],
            2999m);
        var productRepository = new FakeProductRepository([product]);
        var inventoryRepository = new FakeInventoryRepository();
        var handler = new GetAdminInventoryPageQueryHandler(inventoryRepository, productRepository);

        await handler.Handle("franchise-1", 10, null, "CSK-HOME-M");

        Assert.Equal("franchise-1", productRepository.FranchiseId);
        Assert.Equal("CSK-HOME-M", inventoryRepository.Search);
        Assert.Contains("variant-1", inventoryRepository.MatchingVariantIds);
    }

    [Fact]
    public async Task Handle_ShouldRejectPageSizeAboveFifty()
    {
        var handler = new GetAdminInventoryPageQueryHandler(null!, null!);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            handler.Handle("franchise-1", 51, null, null));
    }

    private sealed class FakeInventoryRepository : IInventoryRepository
    {
        public string? Search { get; private set; }
        public IReadOnlyCollection<string> MatchingVariantIds { get; private set; } = [];

        public Task<InventoryItem?> GetByProductAndVariantAsync(
            string franchiseId,
            string productId,
            string variantId,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task SaveAsync(InventoryItem inventoryItem, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task AddAuditAsync(InventoryAudit audit, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<InventoryItem>> GetByFranchiseAsync(
            string franchiseId,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<CursorListingPage<InventoryItem>> GetByFranchisePageAsync(
            string franchiseId,
            int pageSize,
            string? continuationToken,
            string? search,
            IReadOnlyCollection<string> matchingProductIds,
            IReadOnlyCollection<string> matchingVariantIds,
            CancellationToken cancellationToken = default)
        {
            Search = search;
            MatchingVariantIds = matchingVariantIds;
            return Task.FromResult(new CursorListingPage<InventoryItem>([], null));
        }
    }

    private sealed class FakeProductRepository(
        IReadOnlyList<Product> products) : IProductRepository
    {
        public string? FranchiseId { get; private set; }

        public Task AddAsync(Product product, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Product?> GetByIdAsync(
            string franchiseId,
            string productId,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<Product>> GetByFranchiseAsync(
            string? franchiseId,
            bool activeOnly = false,
            CancellationToken cancellationToken = default)
        {
            FranchiseId = franchiseId;
            return Task.FromResult(products);
        }
    }
}
