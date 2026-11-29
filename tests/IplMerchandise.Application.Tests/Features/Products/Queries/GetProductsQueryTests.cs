
using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Application.Features.Products.Queries;
using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Tests.Features.Products.Queries.GetProducts;

public sealed class GetProductsQueryTests
{
    [Fact]
    public async Task Handle_Should_Return_All_Franchise_Products()
    {
        var products = new[]
        {
            CreateProduct("PRODUCT-001", "Jersey"),
            CreateProduct("PRODUCT-002", "Cap")
        };

        var repository = new FakeProductRepository(products);
        var handler = new GetProductsQueryHandler(repository);

        var result = await handler.Handle(
            new GetProductsQuery("MI"));

        Assert.Equal(2, result.Count);
        Assert.Equal("MI", repository.ReceivedFranchiseId);
        Assert.False(repository.ReceivedActiveOnly);
    }

    [Fact]
    public async Task Handle_Should_Return_Products_From_All_Franchises_When_Franchise_Is_Not_Specified()
    {
        var products = new[]
        {
            CreateProduct("PRODUCT-001", "Jersey"),
            CreateProduct("PRODUCT-002", "Cap"),
            new Product("PRODUCT-003", "CSK", "Chennai Cap", null, "Merchandise", [new ProductVariant("VARIANT-003", "CSK-CAP")], 899m)
        };
        var repository = new FakeProductRepository(products);
        var handler = new GetProductsQueryHandler(repository);

        var result = await handler.Handle(new GetProductsQuery(ActiveOnly: true));

        Assert.Equal(3, result.Count);
        Assert.Null(repository.ReceivedFranchiseId);
        Assert.True(repository.ReceivedActiveOnly);
    }

    [Fact]
    public async Task Handle_Should_Request_Active_Products_Only()
    {
        var products = new[]
        {
            CreateProduct("PRODUCT-001", "Jersey", true),
            CreateProduct("PRODUCT-002", "Cap", false)
        };

        var repository = new FakeProductRepository(products);
        var handler = new GetProductsQueryHandler(repository);

        var result = await handler.Handle(
            new GetProductsQuery("MI", true));

        Assert.Single(result);
        Assert.True(result[0].IsActive);
        Assert.True(repository.ReceivedActiveOnly);
    }

    [Fact]
    public async Task Handle_Should_Pass_CancellationToken_To_Repository()
    {
        var repository = new FakeProductRepository([]);
        var handler = new GetProductsQueryHandler(repository);
        using var cancellationSource = new CancellationTokenSource();

        await handler.Handle(
            new GetProductsQuery("MI"),
            cancellationSource.Token);

        Assert.Equal(
            cancellationSource.Token,
            repository.ReceivedCancellationToken);
    }

    [Fact]
    public async Task Handle_Should_Throw_When_Query_Is_Null()
    {
        var handler = new GetProductsQueryHandler(
            new FakeProductRepository([]));

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => handler.Handle(null!));
    }

    [Fact]
    public async Task HandleAdminPage_ShouldForwardFiltersAndPageSize()
    {
        var repository = new FakeProductRepository([]);
        var handler = new GetProductsQueryHandler(repository);

        await handler.HandleAdminPage(25, "cursor", "jersey", "Jersey", "MI", true);

        Assert.Equal(25, repository.AdminPageSize);
        Assert.Equal("cursor", repository.AdminContinuationToken);
        Assert.Equal("jersey", repository.AdminSearch);
        Assert.Equal("Jersey", repository.AdminProductType);
        Assert.Equal("MI", repository.AdminFranchiseId);
        Assert.True(repository.AdminIsActive);
    }

    [Fact]
    public async Task HandleAdminPage_ShouldRejectPageSizeAboveFifty()
    {
        var handler = new GetProductsQueryHandler(new FakeProductRepository([]));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            handler.HandleAdminPage(51, null, null, null, null, null));
    }

    private static Product CreateProduct(
        string id,
        string name,
        bool isActive = true)
    {
        return new Product(
            id,
            "MI",
            name,
            null,
            "Merchandise",
            [
                new ProductVariant(
                    $"{id}-VARIANT",
                    $"{id}-SKU")
            ],
            999m,
            isActive);
    }

    private sealed class FakeProductRepository : IProductRepository
    {
        private readonly IReadOnlyList<Product> _products;

        public string? ReceivedFranchiseId { get; private set; }

        public bool ReceivedActiveOnly { get; private set; }

        public CancellationToken ReceivedCancellationToken { get; private set; }
        public int AdminPageSize { get; private set; }
        public string? AdminContinuationToken { get; private set; }
        public string? AdminSearch { get; private set; }
        public string? AdminProductType { get; private set; }
        public string? AdminFranchiseId { get; private set; }
        public bool? AdminIsActive { get; private set; }

        public FakeProductRepository(IReadOnlyList<Product> products)
        {
            _products = products;
        }

        public Task AddAsync(
            Product product,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<Product?> GetByIdAsync(
            string franchiseId,
            string productId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_products.FirstOrDefault(product =>
                product.FranchiseId == franchiseId && product.Id == productId));
        }

        public Task<IReadOnlyList<Product>> GetByFranchiseAsync(
            string? franchiseId,
            bool activeOnly = false,
            CancellationToken cancellationToken = default)
        {
            ReceivedFranchiseId = franchiseId;
            ReceivedActiveOnly = activeOnly;
            ReceivedCancellationToken = cancellationToken;

            IReadOnlyList<Product> result = [.. _products
                .Where(product =>
                    (franchiseId is null || product.FranchiseId == franchiseId) &&
                    (!activeOnly || product.IsActive))];

            return Task.FromResult(result);
        }

        public Task<ProductListingPage> GetPageAsync(
            string? franchiseId,
            string? productType,
            string? search,
            int pageSize,
            string? continuationToken,
            bool activeOnly = true,
            CancellationToken cancellationToken = default)
        {
            ReceivedFranchiseId = franchiseId;
            ReceivedActiveOnly = activeOnly;
            var filtered = _products.Where(product =>
                (franchiseId is null || product.FranchiseId == franchiseId) &&
                (!activeOnly || product.IsActive) &&
                (productType is null || product.ProductType.Equals(productType, StringComparison.OrdinalIgnoreCase)) &&
                (search is null || product.Name.Contains(search, StringComparison.OrdinalIgnoreCase)))
                .OrderBy(product => product.Name)
                .ThenBy(product => product.Id)
                .ToArray();
            var offset = int.TryParse(continuationToken, out var parsedOffset) ? parsedOffset : 0;
            var items = filtered.Skip(offset).Take(pageSize).ToArray();
            var nextOffset = offset + items.Length;
            return Task.FromResult(new ProductListingPage(items, nextOffset < filtered.Length ? nextOffset.ToString() : null));
        }

        public Task<ProductListingPage> GetAdminPageAsync(
            int pageSize,
            string? continuationToken,
            string? search,
            string? productType,
            string? franchiseId,
            bool? isActive,
            CancellationToken cancellationToken = default)
        {
            AdminPageSize = pageSize;
            AdminContinuationToken = continuationToken;
            AdminSearch = search;
            AdminProductType = productType;
            AdminFranchiseId = franchiseId;
            AdminIsActive = isActive;
            return Task.FromResult(new ProductListingPage([], null));
        }
    }
}
