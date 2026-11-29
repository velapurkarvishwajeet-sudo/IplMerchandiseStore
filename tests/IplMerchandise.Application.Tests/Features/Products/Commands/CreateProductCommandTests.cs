
using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Application.Features.Products.Commands;
using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Tests.Features.Products.Commands.CreateProduct;

public sealed class CreateProductCommandTests
{
    [Fact]
    public async Task Handle_Should_Create_And_Persist_Product()
    {
        var repository = new FakeProductRepository();
        var handler = CreateHandler(repository);
        var command = CreateCommand();

        var productId = await handler.Handle(command);

        Assert.False(string.IsNullOrWhiteSpace(productId));
        Assert.NotNull(repository.AddedProduct);
        Assert.Equal(productId, repository.AddedProduct.Id);
        Assert.Equal("MI", repository.AddedProduct.FranchiseId);
        Assert.Equal("Mumbai Indians Jersey", repository.AddedProduct.Name);
        Assert.Equal(1999m, repository.AddedProduct.Price);
        Assert.Single(repository.AddedProduct.Variants);
    }

    [Fact]
    public async Task Handle_Should_Persist_ProductImageUrl()
    {
        var repository = new FakeProductRepository();
        var handler = CreateHandler(repository);
        var imageUrl = "https://example.test/mi-home-jersey.png";

        await handler.Handle(CreateCommand(imageUrl: imageUrl));

        Assert.Equal(imageUrl, repository.AddedProduct!.ImageUrl);
    }

    [Fact]
    public async Task Handle_Should_Pass_CancellationToken_To_Repository()
    {
        var repository = new FakeProductRepository();
        var handler = CreateHandler(repository);
        using var cancellationSource = new CancellationTokenSource();

        await handler.Handle(
            CreateCommand(),
            cancellationSource.Token);

        Assert.Equal(
            cancellationSource.Token,
            repository.ReceivedCancellationToken);
    }

    [Fact]
    public async Task Handle_Should_Throw_When_Command_Is_Null()
    {
        var handler = CreateHandler();

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => handler.Handle(null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Handle_Should_Reject_Empty_FranchiseId(string franchiseId)
    {
        var handler = CreateHandler();

        var command = CreateCommand(franchiseId: franchiseId);

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.Handle(command));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Handle_Should_Reject_Empty_ProductName(string name)
    {
        var handler = CreateHandler();

        var command = CreateCommand(name: name);

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.Handle(command));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Handle_Should_Reject_Empty_ProductType(string productType)
    {
        var handler = CreateHandler();

        var command = CreateCommand(productType: productType);

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.Handle(command));
    }

    [Fact]
    public async Task Handle_Should_Reject_Unsupported_ProductType()
    {
        var handler = CreateHandler();

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.Handle(CreateCommand(productType: "Collectible")));
    }

    [Fact]
    public async Task Handle_Should_Reject_Null_Variants()
    {
        var handler = CreateHandler();

        var command = new CreateProductCommand(
            "MI",
            "Mumbai Indians Jersey",
            "Official Mumbai Indians jersey",
            "Jersey",
            1999m,
            null!);

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => handler.Handle(command));
    }

    [Fact]
    public async Task Handle_Should_Reject_Product_Without_Variants()
    {
        var handler = CreateHandler();

        var command = CreateCommand(variants: []);

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.Handle(command));
    }

    [Fact]
    public async Task Handle_Should_Reject_NonGuid_VariantId()
    {
        var handler = CreateHandler();
        var command = CreateCommand(variants: [new ProductVariantInput("VARIANT-001", "SKU-1")]);

        await Assert.ThrowsAsync<ArgumentException>(() => handler.Handle(command));
    }

    [Fact]
    public async Task Handle_Should_Reject_ProductPriceWithMoreThanTwoDecimals()
    {
        var handler = CreateHandler();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => handler.Handle(CreateCommand(price: 19.999m)));
    }

    [Fact]
    public async Task Handle_Should_Reject_NonPositive_ProductPrice()
    {
        var handler = CreateHandler();

        var command = CreateCommand(price: 0);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => handler.Handle(command));
    }

    [Fact]
    public async Task Handle_Should_Reject_Duplicate_VariantSkus()
    {
        var handler = CreateHandler();

        var variants = new[]
        {
            new ProductVariantInput("c1c37bc2-3cb6-4f2f-9f7a-74f29d0a11a6", "MI-JERSEY-M"),
            new ProductVariantInput("c1c37bc2-3cb6-4f2f-9f7a-74f29d0a11a7", "MI-JERSEY-M")
        };

        var command = CreateCommand(variants: variants);

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.Handle(command));
    }

    private static CreateProductCommand CreateCommand(
        string franchiseId = "MI",
        string name = "Mumbai Indians Jersey",
        string productType = "Jersey",
        decimal price = 1999m,
        IReadOnlyCollection<ProductVariantInput>? variants = null,
        string? imageUrl = null)
    {
        return new CreateProductCommand(
            franchiseId,
            name,
            "Official Mumbai Indians jersey",
            productType,
            price,
            variants ??
            [
                new ProductVariantInput(
                    "c1c37bc2-3cb6-4f2f-9f7a-74f29d0a11a6",
                    "MI-JERSEY-M",
                    "M")
            ],
            true,
            imageUrl);
    }

    private static CreateProductCommandHandler CreateHandler(
        FakeProductRepository? productRepository = null)
    {
        return new CreateProductCommandHandler(
            productRepository ?? new FakeProductRepository(),
            new FakeFranchiseRepository());
    }

    private sealed class FakeFranchiseRepository : IFranchiseRepository
    {
        public Task<bool> ExistsByCodeAsync(
            string code,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(false);
        }

        public Task<Franchise?> GetByIdAsync(
            string franchiseId,
            CancellationToken cancellationToken = default)
        {
            Franchise? franchise = franchiseId == "MI"
                ? new Franchise("MI", "Mumbai Indians", "MI", null, null, true)
                : null;

            return Task.FromResult(franchise);
        }

        public Task AddAsync(
            Franchise franchise,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<bool> UpdateAsync(
            Franchise franchise,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyList<Franchise>> GetAllAsync(
            bool activeOnly = false,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }
    }

    private sealed class FakeProductRepository : IProductRepository
    {
        public Product? AddedProduct { get; private set; }

        public CancellationToken ReceivedCancellationToken { get; private set; }

        public Task AddAsync(
            Product product,
            CancellationToken cancellationToken = default)
        {
            AddedProduct = product;
            ReceivedCancellationToken = cancellationToken;

            return Task.CompletedTask;
        }

        public Task<Product?> GetByIdAsync(
            string franchiseId,
            string productId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<Product?>(null);
        }

        public Task<IReadOnlyList<Product>> GetByFranchiseAsync(
            string? franchiseId,
            bool activeOnly = false,
            CancellationToken cancellationToken = default)
        {
            ReceivedCancellationToken = cancellationToken;
            return Task.FromResult<IReadOnlyList<Product>>([]);
        }
    }
}
