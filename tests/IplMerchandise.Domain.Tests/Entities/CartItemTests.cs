using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Domain.Tests.Entities;

public sealed class CartItemTests
{
    [Fact]
    public void Constructor_Should_CreateCartItemWithFranchise()
    {
        var item = new CartItem("MI", "PRODUCT-1", "VARIANT-1", 2, 999m, 10);

        Assert.Equal("MI", item.FranchiseId);
        Assert.Equal("PRODUCT-1", item.ProductId);
        Assert.Equal("VARIANT-1", item.VariantId);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(999m, item.UnitPriceAtAdd);
    }

    [Fact]
    public void Restore_Should_PreserveFranchiseAndSnapshot()
    {
        var item = CartItem.Restore("ITEM-1", "CSK", "PRODUCT-2", "VARIANT-2", 3, 799m, 5);

        Assert.Equal("ITEM-1", item.Id);
        Assert.Equal("CSK", item.FranchiseId);
        Assert.Equal(799m, item.UnitPriceAtAdd);
        Assert.Equal(5, item.AvailableQuantityAtAdd);
    }
}
