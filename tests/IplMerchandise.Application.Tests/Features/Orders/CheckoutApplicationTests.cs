using IplMerchandise.Application.Features.Orders.Commands;
using IplMerchandise.Application.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using CartEntity = IplMerchandise.Domain.Entities.Cart;

namespace IplMerchandise.Application.Tests.Features.Orders;

public sealed class CheckoutApplicationTests
{
    [Fact]
    public async Task Checkout_Should_RejectEmptyCart()
    {
        var handler = CreateHandler(new CartEntity("CUSTOMER-1"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new CheckoutCommand("CUSTOMER-1", "KEY-1", "ADDRESS-1")));
    }

    [Fact]
    public async Task Checkout_Should_CompleteCrossFranchiseOrderAndClearCart()
    {
        var cart = new CartEntity("CUSTOMER-1");
        cart.AddItem("MI", "PRODUCT-1", "VARIANT-1", 2, 999m, 10);
        cart.AddItem("CSK", "PRODUCT-2", "VARIANT-2", 1, 799m, 10);

        var cartRepository = new FakeCartRepository(cart);
        var reservationRepository = new FakeReservationRepository();
        var idempotencyRepository = new FakeIdempotencyRepository();
        var orderRepository = new FakeOrderRepository();
        var handler = CreateHandler(cart, cartRepository, reservationRepository, idempotencyRepository, orderRepository);

        var result = await handler.Handle(new CheckoutCommand("CUSTOMER-1", "KEY-1", "ADDRESS-1", 2797m));

        Assert.Equal(OrderStatus.Confirmed, result.Order.Status);
        Assert.Matches("^IPL-[0-9]{8}-[A-Z0-9]{10}$", result.Order.OrderNumber);
        Assert.Equal(2797m, result.Subtotal);
        Assert.Equal(49m, result.ShippingCharge);
        Assert.Equal(2846m, result.GrandTotal);
        Assert.Equal(2, reservationRepository.Reserved.Count);
        Assert.Equal(2, reservationRepository.Committed.Count);
        Assert.All(reservationRepository.Reserved, reservation =>
            Assert.Equal(InventoryReservationStatus.Committed, reservation.Status));
        Assert.Empty(cart.Items);
        Assert.Equal(2, cartRepository.SaveCount);
        Assert.Equal(0, cartRepository.SavedItemCount);

        var replay = await handler.Handle(new CheckoutCommand("CUSTOMER-1", "KEY-1", "ADDRESS-1", 2797m));
        Assert.Same(result.Order, replay.Order);
        Assert.Equal(2, reservationRepository.Reserved.Count);
    }

    [Fact]
    public async Task Checkout_Should_RejectCartMutationWhileProcessing()
    {
        var cart = new CartEntity("CUSTOMER-1");
        cart.AddItem("MI", "PRODUCT-1", "VARIANT-1", 1, 999m, 10);
        var cartRepository = new FakeCartRepository(cart);
        var mutationRejected = false;
        var reservations = new FakeReservationRepository(onReserve: () =>
        {
            try
            {
                cart.AddItem("CSK", "PRODUCT-2", "VARIANT-2", 1, 799m, 10);
            }
            catch (InvalidOperationException)
            {
                mutationRejected = true;
            }
        });
        var handler = CreateHandler(cart, cartRepository, reservations, new FakeIdempotencyRepository(), new FakeOrderRepository());

        var result = await handler.Handle(new CheckoutCommand("CUSTOMER-1", "KEY-RACE", "ADDRESS-1", 999m));

        Assert.Single(result.Order.Items);
        Assert.True(mutationRejected);
        Assert.Empty(cart.Items);
        Assert.Equal(2, cartRepository.SaveCount);
    }

    [Fact]
    public async Task Checkout_Should_RejectMultipleUnitsOfLimitedEditionVariant()
    {
        var cart = new CartEntity("CUSTOMER-1");
        cart.AddItem("MI", "PRODUCT-1", "VARIANT-1", 2, 999m, 10);
        var reservations = new FakeReservationRepository();
        var idempotency = new FakeIdempotencyRepository();
        var handler = CreateHandler(
            cart,
            new FakeCartRepository(cart),
            reservations,
            idempotency,
            new FakeOrderRepository(),
            editionSize: 500);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new CheckoutCommand("CUSTOMER-1", "KEY-LIMITED", "ADDRESS-1", 1998m)));

        Assert.Equal("Limited-edition items are limited to 1 per cart. Please reduce the quantity to 1.", exception.Message);
        Assert.Empty(reservations.Reserved);
        Assert.Equal(0, idempotency.CreateCount);
        Assert.Equal(2, Assert.Single(cart.Items).Quantity);
    }

    [Fact]
    public async Task Checkout_Should_RequireAcceptedSubtotalWhenCurrentPriceDiffersFromCartSnapshot()
    {
        var cart = new CartEntity("CUSTOMER-1");
        cart.AddItem("MI", "PRODUCT-1", "VARIANT-1", 1, 999m, 10);
        var reservations = new FakeReservationRepository();
        var idempotency = new FakeIdempotencyRepository();
        var handler = CreateHandler(cart, new FakeCartRepository(cart), reservations, idempotency, new FakeOrderRepository(), currentProductOnePrice: 1199m);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new CheckoutCommand("CUSTOMER-1", "KEY-ACK", "ADDRESS-1")));

        Assert.Contains("price changed", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(reservations.Reserved);
        Assert.Equal(0, idempotency.CreateCount);
        Assert.Single(cart.Items);
    }

    [Fact]
    public async Task Checkout_Should_RejectChangedAcceptedSubtotalBeforeCreatingIdempotencyRecord()
    {
        var cart = new CartEntity("CUSTOMER-1");
        cart.AddItem("MI", "PRODUCT-1", "VARIANT-1", 1, 999m, 10);
        var reservations = new FakeReservationRepository();
        var idempotency = new FakeIdempotencyRepository();
        var handler = CreateHandler(cart, new FakeCartRepository(cart), reservations, idempotency, new FakeOrderRepository());

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new CheckoutCommand("CUSTOMER-1", "KEY-PRICE", "ADDRESS-1", 998m)));

        Assert.Contains("price changed", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(reservations.Reserved);
        Assert.Equal(0, idempotency.CreateCount);
        Assert.Single(cart.Items);
    }

    [Fact]
    public async Task Checkout_Should_RequireCustomerPhoneBeforeCreatingReservations()
    {
        var cart = new CartEntity("CUSTOMER-1");
        cart.AddItem("MI", "PRODUCT-1", "VARIANT-1", 1, 999m, 10);
        var cartRepository = new FakeCartRepository(cart);
        var reservations = new FakeReservationRepository();
        var handler = CreateHandler(
            cart,
            cartRepository,
            reservations,
            new FakeIdempotencyRepository(),
            new FakeOrderRepository(),
            customerPhone: null);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new CheckoutCommand("CUSTOMER-1", "KEY-1", "ADDRESS-1")));

        Assert.Empty(reservations.Reserved);
        Assert.Single(cart.Items);
    }

    [Fact]
    public async Task Checkout_Should_CompensateEarlierReservationsWhenLaterFranchiseFails()
    {
        var cart = new CartEntity("CUSTOMER-1");
        cart.AddItem("MI", "PRODUCT-1", "VARIANT-1", 1, 999m, 10);
        cart.AddItem("CSK", "PRODUCT-2", "VARIANT-2", 1, 799m, 10);

        var cartRepository = new FakeCartRepository(cart);
        var reservationRepository = new FakeReservationRepository(failAtReservation: 2);
        var idempotencyRepository = new FakeIdempotencyRepository();
        var handler = CreateHandler(cart, cartRepository, reservationRepository, idempotencyRepository, new FakeOrderRepository());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new CheckoutCommand("CUSTOMER-1", "KEY-1", "ADDRESS-1")));

        Assert.Single(reservationRepository.Released);
        Assert.Equal(2, cart.Items.Count);
    }

    [Fact]
    public async Task Reconcile_Should_CompleteProcessingCheckoutAndClearCart()
    {
        var cart = new CartEntity("CUSTOMER-1");
        cart.AddItem("MI", "PRODUCT-1", "VARIANT-1", 1, 999m, 10);
        cart.SetETag("cart-etag-1");
        cart.ClaimForCheckout("KEY-1");

        var address = new OrderShippingAddress("Test Customer", "9876543210", "1 Stadium Road", null, "Mumbai", "MH", "400001");
        var order = new Order("CUSTOMER-1", "IPL-TEST-001", [new OrderItem("MI", "PRODUCT-1", "Mumbai Jersey", "VARIANT-1", "SKU-1", "M", 1, 999m)], address, 49m);
        order.Confirm();

        var idempotency = IdempotencyRecord.Restore(
            Guid.NewGuid().ToString(),
            "CUSTOMER-1",
            "KEY-1",
            "FINGERPRINT",
            IdempotencyStatus.Processing,
            order.Id,
            DateTime.UtcNow,
            DateTime.UtcNow.AddHours(1),
            cartETag: cart.ETag);

        var cartRepository = new FakeCartRepository(cart);
        var idempotencyRepository = new FakeIdempotencyRepository { Incomplete = [idempotency] };
        var orderRepository = new FakeOrderRepository { Existing = order };
        var reservationRepository = new FakeReservationRepository();
        var reservation = new InventoryReservation(
            "RESERVATION-1", "MI", "PRODUCT-1", order.Id, "VARIANT-1", 1);
        reservationRepository.Reserved.Add(reservation);
        var handler = new ReconcileCheckoutCommandHandler(idempotencyRepository, orderRepository, reservationRepository, cartRepository, new FakeCartMutationLock());

        var count = await handler.Handle(new ReconcileCheckoutCommand());

        Assert.Equal(1, count);
        Assert.Empty(cart.Items);
        Assert.Single(reservationRepository.Committed);
        Assert.Equal(InventoryReservationStatus.Committed, reservation.Status);
        Assert.Equal(IdempotencyStatus.Completed, idempotency.Status);
    }

    [Fact]
    public async Task Reconcile_ShouldReleaseClaimAndReservationsWhenOrderWasNotPersisted()
    {
        var cart = new CartEntity("CUSTOMER-1");
        cart.AddItem("MI", "PRODUCT-1", "VARIANT-1", 1, 999m, 10);
        cart.SetETag("cart-etag-1");
        cart.ClaimForCheckout("KEY-INTERRUPTED");
        var record = IdempotencyRecord.Restore(
            Guid.NewGuid().ToString(), "CUSTOMER-1", "KEY-INTERRUPTED", "FINGERPRINT",
            IdempotencyStatus.Processing, "ORDER-INTERRUPTED", DateTime.UtcNow, DateTime.UtcNow.AddHours(1),
            cartETag: cart.ETag);
        var reservation = new InventoryReservation(
            "RESERVATION-INTERRUPTED", "MI", "PRODUCT-1", "ORDER-INTERRUPTED", "VARIANT-1", 1);
        var reservations = new FakeReservationRepository();
        reservations.Reserved.Add(reservation);
        var idempotencyRepository = new FakeIdempotencyRepository { Incomplete = [record] };
        var cartRepository = new FakeCartRepository(cart);
        var handler = new ReconcileCheckoutCommandHandler(
            idempotencyRepository,
            new FakeOrderRepository(),
            reservations,
            cartRepository,
            new FakeCartMutationLock());

        await handler.Handle(new ReconcileCheckoutCommand());

        Assert.Equal(1, cart.Items.Count);
        Assert.Null(cart.CheckoutIdempotencyKey);
        Assert.Single(reservations.Released);
        Assert.Equal(IdempotencyStatus.Failed, record.Status);
    }

    [Fact]
    public async Task Reconcile_ShouldPreserveCartWhenItsVersionChangedAfterCheckoutSnapshot()
    {
        var cart = new CartEntity("CUSTOMER-1");
        cart.AddItem("MI", "PRODUCT-1", "VARIANT-1", 1, 999m, 10);
        cart.SetETag("cart-etag-newer");
        cart.AddItem("CSK", "PRODUCT-2", "VARIANT-2", 1, 799m, 10);

        var address = new OrderShippingAddress("Test Customer", "9876543210", "1 Stadium Road", null, "Mumbai", "MH", "400001");
        var order = new Order("CUSTOMER-1", "IPL-TEST-002", [new OrderItem("MI", "PRODUCT-1", "Mumbai Jersey", "VARIANT-1", "SKU-1", "M", 1, 999m)], address, 49m);
        order.Confirm();
        var record = IdempotencyRecord.Restore(
            Guid.NewGuid().ToString(), "CUSTOMER-1", "KEY-RECOVERY-RACE", "FINGERPRINT",
            IdempotencyStatus.Processing, order.Id, DateTime.UtcNow, DateTime.UtcNow.AddHours(1),
            cartETag: "cart-etag-old");
        var cartRepository = new FakeCartRepository(cart);
        var handler = new ReconcileCheckoutCommandHandler(
            new FakeIdempotencyRepository { Incomplete = [record] },
            new FakeOrderRepository { Existing = order },
            new FakeReservationRepository(),
            cartRepository,
            new FakeCartMutationLock());

        await handler.Handle(new ReconcileCheckoutCommand());

        Assert.Equal(2, cart.Items.Count);
        Assert.Equal(0, cartRepository.SaveCount);
        Assert.Equal(IdempotencyStatus.Completed, record.Status);
    }

    [Fact]
    public async Task Reconcile_ShouldReleaseReservationsForCancelledOrder()
    {
        var address = new OrderShippingAddress("Test Customer", "9876543210", "1 Stadium Road", null, "Mumbai", "MH", "400001");
        var order = new Order("CUSTOMER-1", "IPL-CANCELLED-001", [new OrderItem("MI", "PRODUCT-1", "Mumbai Jersey", "VARIANT-1", "SKU-1", "M", 1, 999m)], address, 49m);
        order.Confirm();
        order.Cancel();
        var idempotency = IdempotencyRecord.Restore(Guid.NewGuid().ToString(), "CUSTOMER-1", "KEY-CANCEL", "FINGERPRINT", IdempotencyStatus.Processing, order.Id, DateTime.UtcNow, DateTime.UtcNow.AddHours(1));
        var reservation = new InventoryReservation(Guid.NewGuid().ToString(), "MI", "PRODUCT-1", order.Id, "VARIANT-1", 1);
        var reservations = new FakeReservationRepository();
        reservations.Reserved.Add(reservation);
        var idempotencyRepository = new FakeIdempotencyRepository { Incomplete = [idempotency] };
        var handler = new ReconcileCheckoutCommandHandler(idempotencyRepository, new FakeOrderRepository { Existing = order }, reservations, new FakeCartRepository(new CartEntity("CUSTOMER-1")), new FakeCartMutationLock());

        await handler.Handle(new ReconcileCheckoutCommand());

        Assert.Empty(reservations.Committed);
        Assert.Single(reservations.Released);
        Assert.Equal(IdempotencyStatus.Completed, idempotency.Status);
    }

    [Fact]
    public async Task Checkout_Should_ReleaseReservationsWhenOrderPersistenceFails()
    {
        var cart = new CartEntity("CUSTOMER-1");
        cart.AddItem("MI", "PRODUCT-1", "VARIANT-1", 1, 999m, 10);
        var reservations = new FakeReservationRepository();
        var handler = CreateHandler(
            cart,
            new FakeCartRepository(cart),
            reservations,
            new FakeIdempotencyRepository(),
            new FakeOrderRepository { ThrowOnAdd = true });

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new CheckoutCommand("CUSTOMER-1", "KEY-ORDER-FAIL", "ADDRESS-1", 999m)));

        Assert.Single(reservations.Reserved);
        Assert.Single(reservations.Released);
        Assert.Single(cart.Items);
    }

    [Fact]
    public async Task Checkout_Should_RejectDifferentRequestWithSameIdempotencyKey()
    {
        var cart = new CartEntity("CUSTOMER-1");
        cart.AddItem("MI", "PRODUCT-1", "VARIANT-1", 1, 999m, 10);
        var idempotencyRepository = new FakeIdempotencyRepository();
        idempotencyRepository.Existing = new IdempotencyRecord("CUSTOMER-1", "KEY-1", "OTHER", TimeSpan.FromHours(1));
        var handler = CreateHandler(cart, new FakeCartRepository(cart), new FakeReservationRepository(), idempotencyRepository, new FakeOrderRepository());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new CheckoutCommand("CUSTOMER-1", "KEY-1", "ADDRESS-1")));
    }

    private static CheckoutCommandHandler CreateHandler(CartEntity cart)
    {
        return CreateHandler(cart, new FakeCartRepository(cart), new FakeReservationRepository(), new FakeIdempotencyRepository(), new FakeOrderRepository());
    }

    private static CheckoutCommandHandler CreateHandler(CartEntity cart, FakeCartRepository cartRepository, FakeReservationRepository reservationRepository, FakeIdempotencyRepository idempotencyRepository, FakeOrderRepository orderRepository, string? customerPhone = "9876543210", decimal currentProductOnePrice = 999m, int? editionSize = null)
    {
        cart.SetETag(cart.ETag ?? "cart-etag-1");
        var customer = new Customer("CUSTOMER-1", "IDENTITY-1", "Test Customer", customerPhone);
        customer.AddAddress(new CustomerAddress("ADDRESS-1", "1 Stadium Road", null, "Mumbai", "MH", "400001", true));

        var productRepository = new FakeProductRepository(currentProductOnePrice, editionSize);
        var inventoryRepository = new FakeInventoryRepository();
        var shippingRepository = new FakeShippingRepository();

        return new CheckoutCommandHandler(
            new FakeCustomerRepository(customer),
            cartRepository,
            new FakeCartMutationLock(),
            productRepository,
            inventoryRepository,
            reservationRepository,
            shippingRepository,
            orderRepository,
            idempotencyRepository,
            NullLogger<CheckoutCommandHandler>.Instance);
    }

    private sealed class FakeCustomerRepository(Customer customer) : ICustomerRepository
    {
        public Task<bool> ExistsByIdentityUserIdAsync(string identityUserId, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task AddAsync(Customer customer, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<Customer?> GetByIdAsync(string customerId, CancellationToken cancellationToken = default) => Task.FromResult<Customer?>(customer);
        public Task<Customer?> GetByIdentityUserIdAsync(string identityUserId, CancellationToken cancellationToken = default) => Task.FromResult<Customer?>(customer);
        public Task SaveAsync(Customer customer, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeCartRepository(CartEntity cart) : ICartRepository
    {
        public int SaveCount { get; private set; }
        public int SavedItemCount { get; private set; } = -1;

        public Task<CartEntity?> GetByCustomerIdAsync(string customerId, CancellationToken cancellationToken = default) => Task.FromResult<CartEntity?>(cart);
        public Task AddAsync(CartEntity cart, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SaveAsync(CartEntity cart, CancellationToken cancellationToken = default)
        {
            SaveCount++;
            SavedItemCount = cart.Items.Count;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeProductRepository(decimal currentProductOnePrice, int? editionSize) : IProductRepository
    {
        public Task AddAsync(Product product, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<Product?> GetByIdAsync(string franchiseId, string productId, CancellationToken cancellationToken = default)
        {
            var variantId = productId == "PRODUCT-1" ? "VARIANT-1" : "VARIANT-2";
            var name = productId == "PRODUCT-1" ? "Mumbai Jersey" : "Chennai Jersey";
            var price = productId == "PRODUCT-1" ? currentProductOnePrice : 799m;
            return Task.FromResult<Product?>(new Product(productId, franchiseId, name, null, "Jersey", [new ProductVariant(variantId, variantId + "-SKU", "M", productId == "PRODUCT-1" ? editionSize : null)], price));
        }
        public Task<IReadOnlyList<Product>> GetByFranchiseAsync(string? franchiseId, bool activeOnly = false, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Product>>([]);
    }

    private sealed class FakeInventoryRepository : IInventoryRepository
    {
        public Task<InventoryItem?> GetByProductAndVariantAsync(string franchiseId, string productId, string variantId, CancellationToken cancellationToken = default) => Task.FromResult<InventoryItem?>(new InventoryItem("INV-" + variantId, franchiseId, productId, variantId, 100));
        public Task SaveAsync(InventoryItem inventoryItem, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddAuditAsync(InventoryAudit audit, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IReadOnlyList<InventoryItem>> GetByFranchiseAsync(string franchiseId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<InventoryItem>>([]);
    }

    private sealed class FakeShippingRepository : IShippingRateRepository
    {
        public Task AddAsync(ShippingRate rate, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SaveAsync(ShippingRate rate, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<ShippingRate?> GetByStateCodeAsync(string stateCode, CancellationToken cancellationToken = default) => Task.FromResult<ShippingRate?>(new ShippingRate(stateCode, 49m));
        public Task<IReadOnlyList<ShippingRate>> GetAllAsync(bool activeOnly = false, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ShippingRate>>([]);
    }

    private sealed class FakeReservationRepository(int failAtReservation = 0, Action? onReserve = null) : IInventoryReservationRepository
    {
        public List<InventoryReservation> Reserved { get; } = [];
        public List<InventoryReservation> Committed { get; } = [];
        public List<InventoryReservation> Released { get; } = [];
        public async Task<InventoryReservation?> ReserveAsync(string franchiseId, string productId, string orderId, string variantId, int quantity, CancellationToken cancellationToken = default)
        {
            onReserve?.Invoke();
            if (failAtReservation > 0 && Reserved.Count + 1 == failAtReservation) return null;
            var reservation = new InventoryReservation(Guid.NewGuid().ToString(), franchiseId, productId, orderId, variantId, quantity);
            Reserved.Add(reservation);
            return reservation;
        }
        public Task ReleaseAsync(InventoryReservation reservation, CancellationToken cancellationToken = default)
        {
            if (reservation.Status == InventoryReservationStatus.Reserved)
            {
                reservation.Release();
                Released.Add(reservation);
            }
            return Task.CompletedTask;
        }
        public Task CommitAsync(InventoryReservation reservation, CancellationToken cancellationToken = default)
        {
            if (reservation.Status == InventoryReservationStatus.Reserved)
            {
                reservation.Commit();
                Committed.Add(reservation);
            }
            return Task.CompletedTask;
        }
        public Task<InventoryReservation?> GetByIdAsync(string franchiseId, string reservationId, CancellationToken cancellationToken = default) => Task.FromResult<InventoryReservation?>(null);
        public Task<IReadOnlyList<InventoryReservation>> GetByOrderIdAsync(string orderId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<InventoryReservation>>(Reserved);
    }

    private sealed class FakeIdempotencyRepository : IIdempotencyRepository
    {
        public IdempotencyRecord? Existing { get; set; }
        public IReadOnlyList<IdempotencyRecord> Incomplete { get; set; } = [];
        public int CreateCount { get; private set; }
        public Task<bool> CreateAsync(IdempotencyRecord record, CancellationToken cancellationToken = default) { CreateCount++; return Task.FromResult(true); }
        public Task<IdempotencyRecord?> GetAsync(string customerId, string idempotencyKey, CancellationToken cancellationToken = default) => Task.FromResult(Existing);
        public Task SaveAsync(IdempotencyRecord record, CancellationToken cancellationToken = default) { Existing = record; return Task.CompletedTask; }
        public Task<IReadOnlyList<IdempotencyRecord>> GetFailedAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<IdempotencyRecord>>([]);
        public Task<IReadOnlyList<IdempotencyRecord>> GetIncompleteAsync(CancellationToken cancellationToken = default) => Task.FromResult(Incomplete);
    }

    private sealed class FakeOrderRepository : IOrderRepository
    {
        public Order? Existing { get; set; }
        public bool ThrowOnAdd { get; init; }
        public Task AddAsync(Order order, IReadOnlyCollection<OrderStatusHistory> history, CancellationToken cancellationToken = default)
        {
            if (ThrowOnAdd)
                throw new InvalidOperationException("Order persistence failed.");
            Existing = order;
            return Task.CompletedTask;
        }
        public Task SaveAsync(Order order, IReadOnlyCollection<OrderStatusHistory> history, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<Order?> GetByIdAsync(string customerId, string orderId, CancellationToken cancellationToken = default) => Task.FromResult(Existing);
        public Task<IReadOnlyList<Order>> GetByCustomerIdAsync(string customerId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Order>>([]);
    }
}
