using IplMerchandise.Application.Features.Cart.Commands;
using IplMerchandise.Application.Features.Cart.Queries;
using IplMerchandise.Application.Tests.Fakes;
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
    public async Task AddItem_Should_RejectVariantAlreadyInCart()
    {
        var existingCart = new CartEntity("CUSTOMER-001");
        existingCart.AddItem("FRANCHISE-001", "PRODUCT-001", "VARIANT-001", 2, 999m, 100);
        var cartRepository = new FakeCartRepository(existingCart);
        var handler = CreateAddCartItemHandler(cartRepository);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.Handle(CreateAddCommand()));

        Assert.Equal("This item variant already exists in the cart.", exception.Message);
        Assert.Null(cartRepository.SavedCart);
        Assert.Equal(2, Assert.Single(existingCart.Items).Quantity);
    }

    [Fact]
    public async Task AddItem_Should_AllowDifferentVariantInExistingCart()
    {
        var existingCart = new CartEntity("CUSTOMER-001");
        existingCart.AddItem("FRANCHISE-001", "PRODUCT-001", "VARIANT-OTHER", 2, 999m, 100);
        var cartRepository = new FakeCartRepository(existingCart);
        var handler = CreateAddCartItemHandler(cartRepository);

        await handler.Handle(CreateAddCommand());

        Assert.Same(existingCart, cartRepository.SavedCart);
        Assert.Equal(2, existingCart.Items.Count);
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
    public async Task AddItem_Should_AllowOnlyOneSimultaneousCartCreation()
    {
        var repository = new RacingCartRepository();
        var idempotency = new FakeIdempotencyRepository();
        var firstHandler = CreateAddCartItemHandler(repository, idempotencyRepository: idempotency);
        var secondHandler = CreateAddCartItemHandler(repository, idempotencyRepository: idempotency);

        var results = await Task.WhenAll(
            TryAddAsync(firstHandler, "create-key-1"),
            TryAddAsync(secondHandler, "create-key-2"));

        Assert.Single(results, succeeded => succeeded);
        Assert.Single(results, succeeded => !succeeded);
        Assert.Equal("CUSTOMER-001", repository.PersistedCart!.Id);

        static async Task<bool> TryAddAsync(AddCartItemCommandHandler handler, string requestId)
        {
            try
            {
                await handler.Handle(CreateAddCommand() with { RequestId = requestId });
                return true;
            }
            catch (StaleWriteException)
            {
                return false;
            }
        }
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
    public async Task AddItem_Should_RejectMultipleUnitsOfLimitedEditionVariant()
    {
        var handler = CreateAddCartItemHandler(
            products: [CreateProduct(editionSize: 500)]);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.Handle(CreateAddCommand(quantity: 2)));

        Assert.Equal("Limited-edition items are limited to 1 per cart. Please reduce the quantity to 1.", exception.Message);
    }

    [Fact]
    public async Task AddItem_Should_AllowOneUnitOfLimitedEditionVariant()
    {
        var repository = new FakeCartRepository();
        var handler = CreateAddCartItemHandler(
            repository,
            products: [CreateProduct(editionSize: 500)]);

        await handler.Handle(CreateAddCommand(quantity: 1));

        Assert.Equal(1, Assert.Single(repository.AddedCart!.Items).Quantity);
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
            new FakeIdempotencyRepository(),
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
    public async Task UpdateItemQuantity_Should_AllowOnlyOneConcurrentWriteForTheSameETag()
    {
        var initialCart = CartEntity.Restore(
            "CUSTOMER-001",
            "CUSTOMER-001",
            DateTime.UtcNow,
            DateTime.UtcNow,
            [CartItem.Restore("ITEM-001", "MI", "PRODUCT-001", "VARIANT-001", 2, 999m, 100)],
            "etag-initial");
        var repository = new ConcurrentCartRepository(initialCart);
        var idempotency = new FakeIdempotencyRepository();
        var firstHandler = CreateConcurrentUpdateHandler(repository, idempotency);
        var secondHandler = CreateConcurrentUpdateHandler(repository, idempotency);

        var results = await Task.WhenAll(
            TryUpdateAsync(firstHandler, 3, "update-key-1"),
            TryUpdateAsync(secondHandler, 4, "update-key-2"));

        Assert.Single(results, succeeded => succeeded);
        Assert.Single(results, succeeded => !succeeded);
        Assert.True(Assert.Single(repository.PersistedCart!.Items).Quantity is 3 or 4);

        static async Task<bool> TryUpdateAsync(UpdateCartItemQuantityCommandHandler handler, int quantity, string requestId)
        {
            try
            {
                await handler.Handle(new UpdateCartItemQuantityCommand(
                    "CUSTOMER-001", "VARIANT-001", quantity, requestId, "etag-initial"));
                return true;
            }
            catch (StaleWriteException)
            {
                return false;
            }
        }
    }

    [Fact]
    public async Task UpdateItemQuantity_Should_RejectMultipleUnitsOfLimitedEditionVariant()
    {
        var cart = CreateCartWithItem();
        var handler = CreateUpdateCartItemQuantityHandler(
            new FakeCartRepository(cart),
            editionSize: 500);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.Handle(new UpdateCartItemQuantityCommand("CUSTOMER-001", "VARIANT-001", 2)));

        Assert.Equal("Limited-edition items are limited to 1 per cart. Please reduce the quantity to 1.", exception.Message);
        Assert.Equal(2, Assert.Single(cart.Items).Quantity);
    }

    [Fact]
    public async Task UpdateItemQuantity_Should_AllowOneUnitOfLimitedEditionVariant()
    {
        var cart = CreateCartWithItem();
        var handler = CreateUpdateCartItemQuantityHandler(
            new FakeCartRepository(cart),
            editionSize: 500);

        await handler.Handle(new UpdateCartItemQuantityCommand("CUSTOMER-001", "VARIANT-001", 1));

        Assert.Equal(1, Assert.Single(cart.Items).Quantity);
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
        var handler = new RemoveCartItemCommandHandler(repository, new FakeIdempotencyRepository());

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
            new FakeIdempotencyRepository());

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
            new FakeIdempotencyRepository());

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
        var handler = new ClearCartCommandHandler(repository, new FakeIdempotencyRepository());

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
            new FakeIdempotencyRepository());

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.Handle(
                new ClearCartCommand("CUSTOMER-001")));
    }

    private static UpdateCartItemQuantityCommandHandler CreateUpdateCartItemQuantityHandler(FakeCartRepository repository, int availableQuantity = 100, int? editionSize = null)
    {
        return new UpdateCartItemQuantityCommandHandler(
            repository,
            new FakeIdempotencyRepository(),
            new FakeProductRepository([CreateProduct(editionSize: editionSize)]),
            new FakeInventoryRepository(CreateInventory(availableQuantity)));
    }

    private static AddCartItemCommandHandler CreateAddCartItemHandler(
     ICartRepository? cartRepository = null,
     IReadOnlyList<Product>? products = null,
     InventoryItem? inventory = null,
     int availableQuantity = 100,
     bool inventoryExists = true,
     FakeIdempotencyRepository? idempotencyRepository = null)
    {
        return new AddCartItemCommandHandler(
            cartRepository ?? new FakeCartRepository(),
            idempotencyRepository ?? new FakeIdempotencyRepository(),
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
        bool variantIsActive = true,
        int? editionSize = null)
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
                    editionSize,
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

    private static UpdateCartItemQuantityCommandHandler CreateConcurrentUpdateHandler(
        ICartRepository repository,
        FakeIdempotencyRepository idempotencyRepository)
    {
        return new UpdateCartItemQuantityCommandHandler(
            repository,
            idempotencyRepository,
            new FakeProductRepository([CreateProduct()]),
            new FakeInventoryRepository(CreateInventory()));
    }

    private sealed class RacingCartRepository : ICartRepository
    {
        private readonly TaskCompletionSource _bothReads = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private CartEntity? _cart;
        private int _readCount;

        public CartEntity? PersistedCart => _cart;

        public async Task<CartEntity?> GetByCustomerIdAsync(string customerId, CancellationToken cancellationToken = default)
        {
            var snapshot = _cart;
            if (Interlocked.Increment(ref _readCount) == 2)
                _bothReads.TrySetResult();
            await _bothReads.Task.WaitAsync(cancellationToken);
            return snapshot;
        }

        public Task AddAsync(CartEntity cart, CancellationToken cancellationToken = default)
        {
            if (Interlocked.CompareExchange(ref _cart, cart, null) is not null)
                throw new StaleWriteException("A cart already exists.");
            return Task.CompletedTask;
        }

        public Task SaveAsync(CartEntity cart, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class ConcurrentCartRepository : ICartRepository
    {
        private readonly object _gate = new();
        private readonly TaskCompletionSource _bothReads = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _bothSaves = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private CartEntity _persistedCart;
        private int _readCount;
        private int _saveCount;

        public ConcurrentCartRepository(CartEntity cart) => _persistedCart = Clone(cart);

        public CartEntity? PersistedCart => Clone(_persistedCart);
        public int SaveCount => _saveCount;

        public async Task<CartEntity?> GetByCustomerIdAsync(string customerId, CancellationToken cancellationToken = default)
        {
            CartEntity snapshot;
            lock (_gate)
                snapshot = Clone(_persistedCart);
            if (Interlocked.Increment(ref _readCount) == 2)
                _bothReads.TrySetResult();
            await _bothReads.Task.WaitAsync(cancellationToken);
            return snapshot;
        }

        public Task AddAsync(CartEntity cart, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public async Task SaveAsync(CartEntity cart, CancellationToken cancellationToken = default)
        {
            if (Interlocked.Increment(ref _saveCount) == 2)
                _bothSaves.TrySetResult();
            await _bothSaves.Task.WaitAsync(cancellationToken);

            lock (_gate)
            {
                if (!string.Equals(cart.ETag, _persistedCart.ETag, StringComparison.Ordinal))
                    throw new StaleWriteException("The cart ETag is stale.");
                cart.SetETag("etag-updated");
                _persistedCart = Clone(cart);
            }
        }

        private static CartEntity Clone(CartEntity cart) => CartEntity.Restore(
            cart.Id,
            cart.CustomerId,
            cart.CreatedAtUtc,
            cart.UpdatedAtUtc,
            cart.Items.Select(item => CartItem.Restore(
                item.Id,
                item.FranchiseId,
                item.ProductId,
                item.VariantId,
                item.Quantity,
                item.UnitPriceAtAdd,
                item.AvailableQuantityAtAdd)),
            cart.ETag);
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
                throw new StaleWriteException("A cart was created concurrently.");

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
