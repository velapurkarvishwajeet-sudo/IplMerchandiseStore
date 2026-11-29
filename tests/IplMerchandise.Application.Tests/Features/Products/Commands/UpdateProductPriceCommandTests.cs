using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Application.Features.Products.Commands;
using IplMerchandise.Domain.Entities;
using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Application.Tests.Features.Products.Commands;

public sealed class UpdateProductPriceCommandTests
{
    [Fact]
    public async Task Handle_ShouldPersistPriceAndImmutableAuditWithReasonAndActor()
    {
        var product = CreateProduct();
        var productRepository = new FakeProductRepository(product);
        var auditRepository = new FakePriceAuditRepository();
        var handler = new UpdateProductPriceCommandHandler(productRepository, auditRepository);

        var updated = await handler.Handle(new UpdateProductPriceCommand(
            "MI", product.Id, 1499.50m, "admin-user-1", "etag-v1", PriceChangeReason.CatalogueUpdate));

        Assert.Equal(1499.50m, updated.Price);
        Assert.Same(product, productRepository.SavedProduct);
        var audit = Assert.Single(auditRepository.Audits);
        Assert.Equal(999m, audit.PreviousPrice);
        Assert.Equal(1499.50m, audit.NewPrice);
        Assert.Equal(PriceChangeReason.CatalogueUpdate, audit.ChangeReason);
        Assert.Equal("admin-user-1", audit.ChangedBy);
    }

    [Fact]
    public async Task Handle_ShouldAcceptQuotedCosmosETag()
    {
        var product = CreateProduct();
        product.SetETag("\"etag-v1\"");
        var productRepository = new FakeProductRepository(product);
        var auditRepository = new FakePriceAuditRepository();
        var handler = new UpdateProductPriceCommandHandler(productRepository, auditRepository);

        var updated = await handler.Handle(new UpdateProductPriceCommand(
            "MI", product.Id, 1499m, "admin-user-1", "\"etag-v1\""));

        Assert.Equal(1499m, updated.Price);
        Assert.Same(product, productRepository.SavedProduct);
        Assert.Single(auditRepository.Audits);
    }

    [Fact]
    public async Task Handle_ShouldRejectStaleEtagWithoutSavingOrAuditing()
    {
        var product = CreateProduct();
        var productRepository = new FakeProductRepository(product);
        var auditRepository = new FakePriceAuditRepository();
        var handler = new UpdateProductPriceCommandHandler(productRepository, auditRepository);

        await Assert.ThrowsAsync<StaleWriteException>(() => handler.Handle(new UpdateProductPriceCommand(
            "MI", product.Id, 1499m, "admin-user-1", "stale-etag")));

        Assert.Null(productRepository.SavedProduct);
        Assert.Empty(auditRepository.Audits);
        Assert.Equal(999m, product.Price);
    }

    [Fact]
    public async Task Handle_ShouldRejectMoreThanTwoFractionalDigits()
    {
        var product = CreateProduct();
        var productRepository = new FakeProductRepository(product);
        var auditRepository = new FakePriceAuditRepository();
        var handler = new UpdateProductPriceCommandHandler(productRepository, auditRepository);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => handler.Handle(new UpdateProductPriceCommand(
            "MI", product.Id, 1499.999m, "admin-user-1", "etag-v1")));

        Assert.Null(productRepository.SavedProduct);
        Assert.Empty(auditRepository.Audits);
    }

    private static Product CreateProduct()
    {
        var product = new Product("product-1", "MI", "Jersey", null, "Jersey",
            [new ProductVariant(Guid.NewGuid().ToString(), "MI-UNIQUE-SKU", "M")], 999m, true);
        product.SetETag("etag-v1");
        return product;
    }

    private sealed class FakeProductRepository(Product product) : IProductRepository
    {
        public Product? SavedProduct { get; private set; }
        public Task AddAsync(Product item, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SaveAsync(Product item, CancellationToken cancellationToken = default)
        {
            SavedProduct = item;
            item.SetETag("etag-v2");
            return Task.CompletedTask;
        }
        public Task<Product?> GetByIdAsync(string franchiseId, string productId, CancellationToken cancellationToken = default) =>
            Task.FromResult<Product?>(franchiseId == product.FranchiseId && productId == product.Id ? product : null);
        public Task<IReadOnlyList<Product>> GetByFranchiseAsync(string? franchiseId, bool activeOnly = false, CancellationToken cancellationToken = default) =>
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
