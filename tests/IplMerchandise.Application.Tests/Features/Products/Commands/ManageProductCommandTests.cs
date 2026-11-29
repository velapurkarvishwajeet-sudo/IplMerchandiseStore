using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Application.Features.Products.Commands;
using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Tests.Features.Products.Commands;

public sealed class ManageProductCommandTests
{
    [Fact]
    public async Task Update_ShouldSaveProductVariantsAndAuditPriceChange()
    {
        var existingVariantId = Guid.NewGuid().ToString();
        var newVariantId = Guid.NewGuid().ToString();
        var product = CreateProduct(existingVariantId);
        var productRepository = new FakeProductRepository(product);
        var auditRepository = new FakePriceAuditRepository();
        var handler = new UpdateProductCommandHandler(productRepository, auditRepository);

        var updated = await handler.Handle(new UpdateProductCommand(
            product.FranchiseId,
            product.Id,
            "Updated Jersey",
            "New description",
            "https://example.test/jersey.png",
            "Jersey",
            1299m,
            true,
            [
                new ProductVariantInput(existingVariantId, "TEAM-M-UPDATED", "M", null, true),
                new ProductVariantInput(newVariantId, "TEAM-L", "L", null, true)
            ],
            "etag-v1",
            "admin-1"));

        Assert.Same(product, updated);
        Assert.Same(product, productRepository.SavedProduct);
        Assert.Equal("Updated Jersey", updated.Name);
        Assert.Equal("https://example.test/jersey.png", updated.ImageUrl);
        Assert.Equal(1299m, updated.Price);
        Assert.Equal("TEAM-M-UPDATED", updated.Variants.Single(item => item.Id == existingVariantId).SKU);
        Assert.Contains(updated.Variants, item => item.Id == newVariantId);
        var audit = Assert.Single(auditRepository.Audits);
        Assert.Equal(999m, audit.PreviousPrice);
        Assert.Equal(1299m, audit.NewPrice);
        Assert.Equal("admin-1", audit.ChangedBy);
    }

    [Fact]
    public async Task Update_ShouldAcceptQuotedCosmosETag()
    {
        var variantId = Guid.NewGuid().ToString();
        var product = CreateProduct(variantId);
        product.SetETag("\"etag-v1\"");
        var productRepository = new FakeProductRepository(product);
        var handler = new UpdateProductCommandHandler(
            productRepository,
            new FakePriceAuditRepository());

        var updated = await handler.Handle(new UpdateProductCommand(
            product.FranchiseId,
            product.Id,
            product.Name,
            product.Description,
            product.ImageUrl,
            product.ProductType,
            product.Price,
            product.IsActive,
            [new ProductVariantInput(variantId, product.Variants.Single().SKU, "M")],
            "\"etag-v1\"",
            "admin-1"));

        Assert.Same(product, updated);
        Assert.Same(product, productRepository.SavedProduct);
    }

    [Fact]
    public async Task Deactivate_ShouldAcceptQuotedCosmosETag()
    {
        var product = CreateProduct(Guid.NewGuid().ToString());
        product.SetETag("\"etag-v1\"");
        var productRepository = new FakeProductRepository(product);
        var handler = new DeactivateProductCommandHandler(productRepository);

        var deactivated = await handler.Handle(new DeactivateProductCommand(
            product.FranchiseId,
            product.Id,
            "\"etag-v1\""));

        Assert.Same(product, deactivated);
        Assert.False(deactivated.IsActive);
        Assert.Same(product, productRepository.SavedProduct);
    }

    [Fact]
    public async Task Update_ShouldRejectRemovingAnExistingVariant()
    {
        var existingVariantId = Guid.NewGuid().ToString();
        var product = CreateProduct(existingVariantId);
        var productRepository = new FakeProductRepository(product);
        var auditRepository = new FakePriceAuditRepository();
        var handler = new UpdateProductCommandHandler(productRepository, auditRepository);

        await Assert.ThrowsAsync<ArgumentException>(() => handler.Handle(new UpdateProductCommand(
            product.FranchiseId,
            product.Id,
            product.Name,
            product.Description,
            product.ImageUrl,
            product.ProductType,
            product.Price,
            product.IsActive,
            [new ProductVariantInput(Guid.NewGuid().ToString(), "TEAM-L", "L")],
            "etag-v1",
            "admin-1")));

        Assert.Null(productRepository.SavedProduct);
        Assert.Empty(auditRepository.Audits);
        Assert.Single(product.Variants);
    }

    [Theory]
    [InlineData("Scarf")]
    [InlineData("Collectible")]
    public async Task Update_ShouldPreserveExistingLegacyProductType(string productType)
    {
        var variantId = Guid.NewGuid().ToString();
        var product = CreateProduct(variantId, productType);
        var productRepository = new FakeProductRepository(product);
        var handler = new UpdateProductCommandHandler(
            productRepository,
            new FakePriceAuditRepository());

        var updated = await handler.Handle(new UpdateProductCommand(
            product.FranchiseId,
            product.Id,
            product.Name,
            product.Description,
            product.ImageUrl,
            productType,
            product.Price,
            product.IsActive,
            [new ProductVariantInput(variantId, product.Variants.Single().SKU, "M")],
            "etag-v1",
            "admin-1"));

        Assert.Same(product, updated);
        Assert.Same(product, productRepository.SavedProduct);
        Assert.Equal(productType, updated.ProductType);
    }

    [Fact]
    public async Task Update_ShouldRejectUnsupportedProductTypeChanges()
    {
        var variantId = Guid.NewGuid().ToString();
        var product = CreateProduct(variantId, "Scarf");
        var productRepository = new FakeProductRepository(product);
        var handler = new UpdateProductCommandHandler(
            productRepository,
            new FakePriceAuditRepository());

        await Assert.ThrowsAsync<ArgumentException>(() => handler.Handle(new UpdateProductCommand(
            product.FranchiseId,
            product.Id,
            product.Name,
            product.Description,
            product.ImageUrl,
            "Uncatalogued",
            product.Price,
            product.IsActive,
            [new ProductVariantInput(variantId, product.Variants.Single().SKU, "M")],
            "etag-v1",
            "admin-1")));

        Assert.Null(productRepository.SavedProduct);
    }

    private static Product CreateProduct(string variantId, string productType = "Jersey")
    {
        var product = new Product(
            "product-1",
            "franchise-1",
            "Test product",
            null,
            productType,
            [new ProductVariant(variantId, "TEAM-M", "M")],
            999m);
        product.SetETag("etag-v1");
        return product;
    }

    private sealed class FakeProductRepository(Product product) : IProductRepository
    {
        public Product? SavedProduct { get; private set; }

        public Task AddAsync(Product item, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task SaveAsync(Product item, CancellationToken cancellationToken = default)
        {
            SavedProduct = item;
            item.SetETag("etag-v2");
            return Task.CompletedTask;
        }

        public Task<Product?> GetByIdAsync(
            string franchiseId,
            string productId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<Product?>(
                franchiseId == product.FranchiseId && productId == product.Id ? product : null);

        public Task<IReadOnlyList<Product>> GetByFranchiseAsync(
            string? franchiseId,
            bool activeOnly = false,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Product>>([product]);
    }

    private sealed class FakePriceAuditRepository : IPriceAuditRepository
    {
        public List<PriceAudit> Audits { get; } = [];

        public Task AddAsync(PriceAudit audit, CancellationToken cancellationToken = default)
        {
            Audits.Add(audit);
            return Task.CompletedTask;
        }
    }
}
