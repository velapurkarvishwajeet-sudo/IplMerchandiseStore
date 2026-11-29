using IplMerchandise.Domain.Entities;
using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Domain.Tests.Entities;

public sealed class OrderStatusHistoryTests
{
    [Fact]
    public void Constructor_Should_CreateInitialHistoryEntry()
    {
        var history = new OrderStatusHistory("ORDER-1", null, OrderStatus.Pending, "Checkout initiated.");

        Assert.Equal("ORDER-1", history.OrderId);
        Assert.Null(history.PreviousStatus);
        Assert.Equal(OrderStatus.Pending, history.NewStatus);
        Assert.Equal("Checkout initiated.", history.Remarks);
    }

    [Fact]
    public void Restore_Should_PreserveTimestampAndIdentifier()
    {
        var changedAt = DateTime.UtcNow.AddMinutes(-5);

        var history = OrderStatusHistory.Restore("HISTORY-1", "ORDER-1", OrderStatus.Pending, OrderStatus.Confirmed, "Confirmed", changedAt);

        Assert.Equal("HISTORY-1", history.Id);
        Assert.Equal(OrderStatus.Pending, history.PreviousStatus);
        Assert.Equal(OrderStatus.Confirmed, history.NewStatus);
        Assert.Equal(changedAt, history.ChangedAtUtc);
    }
}
