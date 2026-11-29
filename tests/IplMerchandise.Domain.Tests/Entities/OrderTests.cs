using IplMerchandise.Domain.Entities;
using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Domain.Tests.Entities;

public sealed class OrderTests
{
    [Fact]
    public void Constructor_Should_CreatePendingCODOrder()
    {
        var order = CreateOrder();

        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(PaymentMethod.CashOnDelivery, order.PaymentMethod);
        Assert.Equal(PaymentStatus.Pending, order.PaymentStatus);
        Assert.Equal(49m, order.ShippingCharge);
        Assert.Single(order.StatusHistory);
    }

    [Fact]
    public void Lifecycle_Should_AdvanceToDeliveredWithoutMarkingPaid()
    {
        var order = CreateOrder();

        order.Confirm();
        order.StartProcessing();
        order.MarkAsPacked();
        order.Ship();
        order.Deliver();

        Assert.Equal(OrderStatus.Delivered, order.Status);
        Assert.Equal(PaymentStatus.Pending, order.PaymentStatus);
        Assert.Equal(6, order.StatusHistory.Count);
    }

    [Fact]
    public void Cancel_Should_CancelPendingOrder()
    {
        var order = CreateOrder();

        order.Cancel();

        Assert.Equal(OrderStatus.Cancelled, order.Status);
    }

    [Fact]
    public void Cancel_Should_RejectShippedOrder()
    {
        var order = CreateOrder();
        order.Confirm();
        order.StartProcessing();
        order.MarkAsPacked();
        order.Ship();

        Assert.Throws<InvalidOperationException>(() => order.Cancel());
    }

    private static Order CreateOrder()
    {
        var address = new OrderShippingAddress("Test Customer", "9876543210", "1 Stadium Road", null, "Mumbai", "MH", "400001");
        var item = new OrderItem("MI", "PRODUCT-1", "Mumbai Jersey", "VARIANT-1", "SKU-1", "M", 1, 999m);
        return new Order("CUSTOMER-1", "IPL-TEST-001", [item], address, 49m);
    }
}
