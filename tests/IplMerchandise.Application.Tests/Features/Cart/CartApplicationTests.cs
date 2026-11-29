
using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Application.Features.Cart.Commands;
using IplMerchandise.Application.Features.Cart.Queries;
using IplMerchandise.Application.Tests.Fakes;
using IplMerchandise.Domain.Entities;
using CartEntity = IplMerchandise.Domain.Entities.Cart;

namespace IplMerchandise.Application.Tests.Features.Cart;

public sealed class CartApplicationTests
{
    [Fact]
    public async Task AddItem_Should_CreateCart_WhenCustomerHasNoCart()
    {
        var cartRepository = new FakeCartRepository();
        var handler = CreateAddCartItemHandler(cartRepository);

        await handler.Handle(CreateAddCommand());

        Assert.NotNull(cartRepository.AddedCart);
        Assert.Null(cartRepository.SavedCart);
        Assert.Equal("CUSTOMER-001", cartRepository.AddedCart!.CustomerId);

        var item = Assert.Single(cartRepository.AddedCart.Items);
        Assert.Equal("PRODUCT-001", item.ProductId);
        Assert.Equal("VARIANT-001", item.VariantId);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(999m, item.UnitPriceAtAdd);
        Assert.Equal(100, item.AvailableQuantityAtAdd);
    }

    [Fact]
    public async Task AddItem_ShouldAcquireAndReleaseCustomerCartLock()
    {
        var mutationLock = new FakeCartMutationLock();
        var handler = CreateAddCartItemHandler(cartMutationLock: mutationLock);

        await handler.Handle(CreateAddCommand());

        Assert.Equal(["CUSTOMER-001"], mutationLock.AcquiredCustomers);
        Assert.Equal(1, mutationLock.ReleaseCount);
    }

    [Fact]
    public async Task AddItem_Should_UpdateExistingCart_WhenCustomerAlreadyHasCart()
    {
        var existingCart = new CartEntity("CUSTOMER-001");

        var cartRepository = new FakeCartRepository(existingCart);
        var handler = CreateAddCartItemHandler(cartRepository);

        await handler.Handle(CreateAddCommand());

        Assert.Null(cartRepository.AddedCart);
        Assert.Same(existingCart, cartRepository.SavedCart);
        Assert.Single(existingCart.Items);
    }

    [Fact]
    public async Task AddItem_Should_MatchQuotedPersistedETag()
    {
        var existingCart = CartEntity.Restore(
            "CART-1",
            "CUSTOMER-001",
            DateTime.UtcNow,
            DateTime.UtcNow,
            [],
            "\"etag-current\"");
        var repository = new FakeCartRepository(existingCart);
        var handler = CreateAddCartItemHandler(repository);

        await handler.Handle(CreateAddCommand() with { ExpectedETag = "etag-current" });

        Assert.Single(existingCart.Items);
        Assert.Same(existingCart, repository.SavedCart);
    }

    [Fact]
    public async Task AddItem_Should_NotApplySameRequestIdTwice()
    {
        var repository = new FakeCartRepository();
        var handler = CreateAddCartItemHandler(repository);
        var command = CreateAddCommand() with { RequestId = "add-request-1" };

        await handler.Handle(command);
        await handler.Handle(command);

        Assert.Equal(2, Assert.Single(repository.AddedCart!.Items).Quantity);
    }

    [Fact]
    public async Task AddItem_Should_RejectRequestIdReusedWithDifferentPayload()
    {
        var repository = new FakeCartRepository();
        var handler = CreateAddCartItemHandler(repository);
        await handler.Handle(CreateAddCommand() with { RequestId = "add-request-2" });

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.Handle(CreateAddCommand(quantity: 3) with { RequestId = "add-request-2" }));
    }

    [Fact]
    public async Task AddItem_Should_TranslateConcurrentCreateToStaleWrite()
    {
        var repository = new FakeCartRepository { ThrowOnAdd = true };
        var handler = CreateAddCartItemHandler(repository);

        await Assert.ThrowsAsync<StaleWriteException>(() =>
            handler.Handle(CreateAddCommand() with { RequireCartMissing = true }));
    }

    [Fact]
    public async Task AddItem_Should_Reject_WhenIfNoneMatchIsUsedForExistingCart()
    {
        var cart = CartEntity.Restore("CART-1", "CUSTOMER-001", DateTime.UtcNow, DateTime.UtcNow, [], "etag-current");
        var repository = new FakeCartRepository(cart);
        var handler = CreateAddCartItemHandler(repository);

        await Assert.ThrowsAsync<StaleWriteException>(() =>
            handler.Handle(CreateAddCommand() with { RequireCartMissing = true, RequestId = "create-cart" }));

        Assert.Empty(cart.Items);
    }

    [Fact]
    public async Task AddItem_Should_Reject_WhenProductDoesNotExist()
    {
        var handler = CreateAddCartItemHandler(
            products: []);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.Handle(CreateAddCommand()));
    }

    [Fact]
    public async Task AddItem_Should_Reject_WhenProductIsInactive()
    {
        var product = CreateProduct(isActive: false);

        var handler = CreateAddCartItemHandler(
            products: [product]);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.Handle(CreateAddCommand()));
    }

    [Fact]
    public async Task AddItem_Should_Reject_WhenVariantDoesNotExist()
    {
        var product = CreateProduct();

        var handler = CreateAddCartItemHandler(
            products: [product]);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.Handle(
                CreateAddCommand(variantId: "UNKNOWN-VARIANT")));
    }

    [Fact]
    public async Task AddItem_Should_Reject_WhenVariantIsInactive()
    {
        var product = CreateProduct(
            variantIsActive: false);

        var handler = CreateAddCartItemHandler(
            products: [product]);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.Handle(CreateAddCommand()));
    }

    [Fact]
    public async Task AddItem_Should_Reject_WhenInventoryDoesNotExist()
    {
        var handler = CreateAddCartItemHandler(
            inventoryExists: false);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.Handle(CreateAddCommand()));
    }

    [Fact]
    public async Task AddItem_Should_Reject_WhenQuantityExceedsAvailableStock()
    {
        var handler = CreateAddCartItemHandler(
            availableQuantity: 1);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.Handle(CreateAddCommand(quantity: 2)));
    }

    [Fact]
    public async Task AddItem_Should_RejectNullCommand()
    {
        var handler = CreateAddCartItemHandler();

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => handler.Handle(null!));
    }

    [Fact]
    public async Task AddItem_Should_PassCancellationTokenToRepositories()
    {
        var cartRepository = new FakeCartRepository();
        var productRepository = new FakeProductRepository([CreateProduct()]);
        var inventoryRepository = new FakeInventoryRepository(CreateInventory());

        var handler = new AddCartItemCommandHandler(
            cartRepository,
            new FakeCartMutationLock(),
            productRepository,
            inventoryRepository);

        using var cancellationSource = new CancellationTokenSource();

        await handler.Handle(
            CreateAddCommand(),
            cancellationSource.Token);

        Assert.Equal(
            cancellationSource.Token,
            cartRepository.ReceivedCancellationToken);

        Assert.Equal(
            cancellationSource.Token,
            productRepository.ReceivedCancellationToken);

        Assert.Equal(
            cancellationSource.Token,
            inventoryRepository.ReceivedCancellationToken);
    }

    [Fact]
    public async Task UpdateItemQuantity_Should_SaveCart_WhenItemExists()
    {
        var cart = CreateCartWithItem();
        var repository = new FakeCartRepository(cart);
        var handler = CreateUpdateCartItemQuantityHandler(repository);

        await handler.Handle(
            new UpdateCartItemQuantityCommand(
                "CUSTOMER-001",
                "VARIANT-001",
                5));

        Assert.Same(cart, repository.SavedCart);
        Assert.Equal(5, Assert.Single(cart.Items).Quantity);
    }

    [Fact]
    public async Task UpdateItemQuantity_Should_Reject_WhenCurrentStockIsInsufficient()
    {
        var cart = CreateCartWithItem();
        var handler = CreateUpdateCartItemQuantityHandler(new FakeCartRepository(cart), availableQuantity: 3);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.Handle(new UpdateCartItemQuantityCommand("CUSTOMER-001", "VARIANT-001", 4)));
    }

    [Fact]
    public async Task UpdateItemQuantity_Should_Reject_WhenClientETagIsStale()
    {
        var cart = CreateCartWithItem();
        cart = CartEntity.Restore(cart.Id, cart.CustomerId, cart.CreatedAtUtc, cart.UpdatedAtUtc, cart.Items, "etag-current");
        var handler = CreateUpdateCartItemQuantityHandler(new FakeCartRepository(cart));

        await Assert.ThrowsAsync<StaleWriteException>(() =>
            handler.Handle(new UpdateCartItemQuantityCommand("CUSTOMER-001", "VARIANT-001", 5, ExpectedETag: "etag-stale")));

        Assert.Equal(2, Assert.Single(cart.Items).Quantity);
    }

    [Fact]
    public async Task UpdateItemQuantity_Should_Reject_WhenCartDoesNotExist()
    {
        var handler = CreateUpdateCartItemQuantityHandler(new FakeCartRepository());

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.Handle(
                new UpdateCartItemQuantityCommand(
                    "CUSTOMER-001",
                    "VARIANT-001",
                    2)));
    }

    [Fact]
    public async Task UpdateItemQuantity_Should_RejectNullCommand()
    {
        var handler = CreateUpdateCartItemQuantityHandler(new FakeCartRepository());

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => handler.Handle(null!));
    }

    [Fact]
    public async Task RemoveItem_Should_SaveCart_WhenItemExists()
    {
        var cart = CreateCartWithItem();
        var repository = new FakeCartRepository(cart);
        var handler = new RemoveCartItemCommandHandler(repository, new FakeCartMutationLock());

        await handler.Handle(
            new RemoveCartItemCommand(
                "CUSTOMER-001",
                "VARIANT-001"));

        Assert.Same(cart, repository.SavedCart);
        Assert.Empty(cart.Items);
    }

    [Fact]
    public async Task RemoveItem_Should_Reject_WhenCartDoesNotExist()
    {
        var handler = new RemoveCartItemCommandHandler(
            new FakeCartRepository(),
            new FakeCartMutationLock());

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.Handle(
                new RemoveCartItemCommand(
                    "CUSTOMER-001",
                    "VARIANT-001")));
    }

    [Fact]
    public async Task RemoveItem_Should_Reject_WhenVariantDoesNotExist()
    {
        var cart = CreateCartWithItem();
        var handler = new RemoveCartItemCommandHandler(
            new FakeCartRepository(cart),
            new FakeCartMutationLock());

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => handler.Handle(
                new RemoveCartItemCommand(
                    "CUSTOMER-001",
                    "UNKNOWN-VARIANT")));
    }

    [Fact]
    public async Task GetCart_Should_ReturnCustomerCart()
    {
        var cart = CreateCartWithItem();
        var repository = new FakeCartRepository(cart);
        var handler = new GetCartQueryHandler(repository);

        var result = await handler.Handle(
            new GetCartQuery("CUSTOMER-001"));

        Assert.Same(cart, result);
    }

    [Fact]
    public async Task GetCart_Should_ReturnNull_WhenCartDoesNotExist()
    {
        var handler = new GetCartQueryHandler(
            new FakeCartRepository());

        var result = await handler.Handle(
            new GetCartQuery("CUSTOMER-001"));

        Assert.Null(result);
    }

    [Fact]
    public async Task GetCart_Should_RejectNullQuery()
    {
        var handler = new GetCartQueryHandler(
            new FakeCartRepository());

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => handler.Handle(null!));
    }

    [Fact]
    public async Task GetCart_Should_PassCancellationTokenToRepository()
    {
        var repository = new FakeCartRepository();
        var handler = new GetCartQueryHandler(repository);

        using var cancellationSource = new CancellationTokenSource();

        await handler.Handle(
            new GetCartQuery("CUSTOMER-001"),
            cancellationSource.Token);

        Assert.Equal(
            cancellationSource.Token,
            repository.ReceivedCancellationToken);
    }

    [Fact]
    public async Task ClearCart_Should_RemoveAllItemsAndSaveCart()
    {
        var cart = CreateCartWithItem();
        cart.AddItem(
            "PRODUCT-002",
            "VARIANT-002",
            1,
            799m,
            10);

        var repository = new FakeCartRepository(cart);
        var handler = new ClearCartCommandHandler(repository, new FakeCartMutationLock());

        await handler.Handle(
            new ClearCartCommand("CUSTOMER-001"));

        Assert.Same(cart, repository.SavedCart);
        Assert.Empty(cart.Items);
        Assert.Equal(0, cart.TotalQuantity);
        Assert.Equal(0m, cart.TotalAmount);
    }

    [Fact]
    public async Task ClearCart_Should_Reject_WhenCartDoesNotExist()
    {
        var handler = new ClearCartCommandHandler(
            new FakeCartRepository(),
            new FakeCartMutationLock());

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.Handle(
                new ClearCartCommand("CUSTOMER-001")));
    }

    private static UpdateCartItemQuantityCommandHandler CreateUpdateCartItemQuantityHandler(FakeCartRepository repository, int availableQuantity = 100)
    {
        return new UpdateCartItemQuantityCommandHandler(
            repository,
            new FakeCartMutationLock(),
            new FakeProductRepository([CreateProduct()]),
            new FakeInventoryRepository(CreateInventory(availableQuantity)));
    }

    private static AddCartItemCommandHandler CreateAddCartItemHandler(
     FakeCartRepository? cartRepository = null,
     IReadOnlyList<Product>? products = null,
     InventoryItem? inventory = null,
     int availableQuantity = 100,
     bool inventoryExists = true,
     FakeCartMutationLock? cartMutationLock = null)
    {
        return new AddCartItemCommandHandler(
            cartRepository ?? new FakeCartRepository(),
            cartMutationLock ?? new FakeCartMutationLock(),
            new FakeProductRepository(
                products ?? [CreateProduct()]),
            new FakeInventoryRepository(
                inventoryExists
                    ? inventory ?? CreateInventory(availableQuantity)
                    : null));
    }

    private static AddCartItemCommand CreateAddCommand(
        string variantId = "VARIANT-001",
        int quantity = 2)
    {
        return new AddCartItemCommand(
            "CUSTOMER-001",
            "MI",
            "PRODUCT-001",
            variantId,
            quantity);
    }

    private static Product CreateProduct(
        bool isActive = true,
        bool variantIsActive = true)
    {
        return new Product(
            "PRODUCT-001",
            "MI",
            "Mumbai Indians Jersey",
            "Official team jersey",
            "Jersey",
            [
                new ProductVariant(
                    "VARIANT-001",
                    "MI-JERSEY-M",
                    "M",
                    isActive: variantIsActive)
            ],
            999m,
            isActive);
    }

    private static InventoryItem CreateInventory(
        int availableQuantity = 100)
    {
        return new InventoryItem(
            "INVENTORY-001",
            "MI",
            "PRODUCT-001",
            "VARIANT-001",
            availableQuantity);
    }

    private static CartEntity CreateCartWithItem()
    {
        var cart = new CartEntity("CUSTOMER-001");

        cart.AddItem(
            "MI",
            "PRODUCT-001",
            "VARIANT-001",
            2,
            999m,
            100);

        return cart;
    }

    private sealed class FakeCartRepository : ICartRepository
    {
        private readonly CartEntity? _existingCart;

        public CartEntity? AddedCart { get; private set; }

        public CartEntity? SavedCart { get; private set; }

        public bool ThrowOnAdd { get; init; }

        public CancellationToken ReceivedCancellationToken { get; private set; }

        public FakeCartRepository(CartEntity? existingCart = null)
        {
            _existingCart = existingCart;
        }

        public Task<CartEntity?> GetByCustomerIdAsync(
            string customerId,
            CancellationToken cancellationToken = default)
        {
            ReceivedCancellationToken = cancellationToken;

            return Task.FromResult(_existingCart ?? AddedCart);
        }

        public Task AddAsync(
            CartEntity cart,
            CancellationToken cancellationToken = default)
        {
            if (ThrowOnAdd)
                throw new InvalidOperationException("A cart was created concurrently.");

            AddedCart = cart;
            ReceivedCancellationToken = cancellationToken;

            return Task.CompletedTask;
        }

        public Task SaveAsync(
            CartEntity cart,
            CancellationToken cancellationToken = default)
        {
            SavedCart = cart;
            ReceivedCancellationToken = cancellationToken;

            return Task.CompletedTask;
        }
    }

    private sealed class FakeProductRepository : IProductRepository
    {
        private readonly IReadOnlyList<Product> _products;

        public CancellationToken ReceivedCancellationToken { get; private set; }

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
            ReceivedCancellationToken = cancellationToken;

            return Task.FromResult(_products.FirstOrDefault(product =>
                product.FranchiseId == franchiseId && product.Id == productId));
        }

        public Task<IReadOnlyList<Product>> GetByFranchiseAsync(
            string? franchiseId,
            bool activeOnly = false,
            CancellationToken cancellationToken = default)
        {
            ReceivedCancellationToken = cancellationToken;

            IReadOnlyList<Product> result = _products
                .Where(product =>
                    product.FranchiseId == franchiseId &&
                    (!activeOnly || product.IsActive))
                .ToList();

            return Task.FromResult(result);
        }
    }

    private sealed class FakeInventoryRepository : IInventoryRepository
    {
        private readonly InventoryItem? _inventory;

        public CancellationToken ReceivedCancellationToken { get; private set; }

        public FakeInventoryRepository(InventoryItem? inventory)
        {
            _inventory = inventory;
        }

        public Task<InventoryItem?> GetByProductAndVariantAsync(
            string franchiseId,
            string productId,
            string variantId,
            CancellationToken cancellationToken = default)
        {
            ReceivedCancellationToken = cancellationToken;

            if (_inventory is null ||
                _inventory.FranchiseId != franchiseId ||
                _inventory.ProductId != productId ||
                _inventory.VariantId != variantId)
            {
                return Task.FromResult<InventoryItem?>(null);
            }

            return Task.FromResult<InventoryItem?>(_inventory);
        }

        public Task SaveAsync(
            InventoryItem inventoryItem,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task AddAuditAsync(
            InventoryAudit audit,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyList<InventoryItem>> GetByFranchiseAsync(
            string franchiseId,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }
    }
}
