using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Domain.Tests.Entities;

public sealed class OrderItemTests
{
    [Fact]
    public void Constructor_Should_CreateImmutablePriceSnapshot()
    {
        var item = new OrderItem("MI", "PRODUCT-1", "Mumbai Jersey", "VARIANT-1", "SKU-1", "M", 2, 999m);

        Assert.Equal("MI", item.FranchiseId);
        Assert.Equal("Mumbai Jersey", item.ProductName);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(999m, item.UnitPrice);
        Assert.Equal(1998m, item.TotalPrice);
    }

    [Fact]
    public void Restore_Should_PreserveIdentifierAndSnapshot()
    {
        var item = OrderItem.Restore("ITEM-1", "CSK", "PRODUCT-2", "Chennai Jersey", "VARIANT-2", "SKU-2", "L", 1, 799m);

        Assert.Equal("ITEM-1", item.Id);
        Assert.Equal("CSK", item.FranchiseId);
        Assert.Equal(799m, item.UnitPrice);
    }
}
