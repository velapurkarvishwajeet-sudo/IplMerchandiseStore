using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Application.Features.Orders.Commands;
using IplMerchandise.Domain.Entities;
using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Application.Tests.Features.Orders;

public sealed class OrderLifecycleApplicationTests
{
    [Fact]
    public async Task ProcessingLifecycle_Should_AdvanceThroughFulfilmentStatuses()
    {
        var order = CreateOrder();
        var repository = new FakeOrderRepository(order);
        var reservationRepository = new FakeReservationRepository();

        var cancelHandler = new CancelOrderCommandHandler(repository, reservationRepository);
        Assert.NotNull(cancelHandler);

        var handler = new UpdateOrderStatusCommandHandler(repository);

        await handler.Handle(new UpdateOrderStatusCommand("CUSTOMER-1", order.Id, OrderStatus.Confirmed));
        await handler.Handle(new UpdateOrderStatusCommand("CUSTOMER-1", order.Id, OrderStatus.Processing));
        await handler.Handle(new UpdateOrderStatusCommand("CUSTOMER-1", order.Id, OrderStatus.Packed));
        await handler.Handle(new UpdateOrderStatusCommand("CUSTOMER-1", order.Id, OrderStatus.Shipped));
        await handler.Handle(new UpdateOrderStatusCommand("CUSTOMER-1", order.Id, OrderStatus.Delivered));

        Assert.Equal(OrderStatus.Delivered, order.Status);
    }

    [Fact]
    public async Task Cancel_Should_ReleaseReservedInventoryAndCancelOrder()
    {
        var order = CreateOrder();
        var reservation = new InventoryReservation(
            "RESERVATION-1", "MI", "PRODUCT-1", order.Id, "VARIANT-1", 1);
        var repository = new FakeOrderRepository(order);
        var reservationRepository = new FakeReservationRepository([reservation]);
        var handler = new CancelOrderCommandHandler(repository, reservationRepository);

        await handler.Handle(new CancelOrderCommand("CUSTOMER-1", order.Id));

        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Single(reservationRepository.Released);
    }

    [Fact]
    public async Task Cancel_Should_CancelConfirmedOrderBeforeShipment()
    {
        var order = CreateOrder();
        order.Confirm();
        var repository = new FakeOrderRepository(order);
        var reservationRepository = new FakeReservationRepository();

        await new CancelOrderCommandHandler(repository, reservationRepository)
            .Handle(new CancelOrderCommand("CUSTOMER-1", order.Id));

        Assert.Equal(OrderStatus.Cancelled, order.Status);
    }

    private static Order CreateOrder()
    {
        var address = new OrderShippingAddress("Test Customer", "9876543210", "1 Stadium Road", null, "Mumbai", "MH", "400001");
        var item = new OrderItem("MI", "PRODUCT-1", "Mumbai Jersey", "VARIANT-1", "SKU-1", "M", 1, 999m);
        return new Order("CUSTOMER-1", "IPL-TEST-001", [item], address, 49m);
    }

    private sealed class FakeOrderRepository(Order order) : IOrderRepository
    {
        public Task AddAsync(Order order, IReadOnlyCollection<IplMerchandise.Domain.Entities.OrderStatusHistory> history, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SaveAsync(Order order, IReadOnlyCollection<IplMerchandise.Domain.Entities.OrderStatusHistory> history, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<Order?> GetByIdAsync(string customerId, string orderId, CancellationToken cancellationToken = default) => Task.FromResult<Order?>(order);
        public Task<IReadOnlyList<Order>> GetByCustomerIdAsync(string customerId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Order>>([order]);
    }

    private sealed class FakeReservationRepository(IReadOnlyList<InventoryReservation>? reservations = null) : IInventoryReservationRepository
    {
        public List<InventoryReservation> Released { get; } = [];

        public Task<InventoryReservation?> ReserveAsync(string franchiseId, string productId, string orderId, string variantId, int quantity, CancellationToken cancellationToken = default) => Task.FromResult<InventoryReservation?>(null);
        public Task ReleaseAsync(InventoryReservation reservation, CancellationToken cancellationToken = default) { Released.Add(reservation); return Task.CompletedTask; }
        public Task CommitAsync(InventoryReservation reservation, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<InventoryReservation?> GetByIdAsync(string franchiseId, string reservationId, CancellationToken cancellationToken = default) => Task.FromResult<InventoryReservation?>(null);
        public Task<IReadOnlyList<InventoryReservation>> GetByOrderIdAsync(string orderId, CancellationToken cancellationToken = default) => Task.FromResult(reservations ?? []);
    }
}
