using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Domain.Tests.Entities;

public class CartTests
{
    [Fact]
    public void Constructor_Should_CreateCart_WhenCustomerIdIsValid()
    {
        var cart = new Cart("customer-123");

        Assert.NotNull(cart.Id);
        Assert.Equal("customer-123", cart.CustomerId);
        Assert.Empty(cart.Items);
        Assert.Equal(0, cart.TotalQuantity);
        Assert.Equal(0m, cart.TotalAmount);
    }

    [Fact]
    public void Constructor_Should_RejectNullCustomerId()
    {
        Assert.Throws<ArgumentException>(() => new Cart(null!));
    }

    [Fact]
    public void Constructor_Should_RejectEmptyCustomerId()
    {
        Assert.Throws<ArgumentException>(() => new Cart(" "));
    }

    [Fact]
    public void AddItem_Should_AddNewItem_WhenVariantDoesNotExist()
    {
        var cart = new Cart("customer-123");

        cart.AddItem("product-1", "variant-1", 2, 499m, 10);

        var item = Assert.Single(cart.Items);

        Assert.Equal("product-1", item.ProductId);
        Assert.Equal("variant-1", item.VariantId);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(499m, item.UnitPriceAtAdd);
        Assert.Equal(10, item.AvailableQuantityAtAdd);
    }

    [Fact]
    public void AddItem_Should_IncreaseQuantity_WhenVariantAlreadyExists()
    {
        var cart = new Cart("customer-123");

        cart.AddItem("product-1", "variant-1", 2, 499m, 10);
        cart.AddItem("product-1", "variant-1", 3, 499m, 10);

        var item = Assert.Single(cart.Items);

        Assert.Equal(5, item.Quantity);
    }

    [Fact]
    public void AddItem_Should_PreservePriceAndRefreshStock_WhenVariantAlreadyExists()
    {
        var cart = new Cart("customer-123");

        cart.AddItem("product-1", "variant-1", 2, 499m, 10);
        cart.AddItem("product-1", "variant-1", 1, 599m, 20);

        var item = Assert.Single(cart.Items);

        Assert.Equal(499m, item.UnitPriceAtAdd);
        Assert.Equal(20, item.AvailableQuantityAtAdd);
        Assert.Equal(3, item.Quantity);
    }

    [Fact]
    public void AddItem_Should_AllowMultipleVariants()
    {
        var cart = new Cart("customer-123");

        cart.AddItem("product-1", "variant-1", 2, 499m, 10);
        cart.AddItem("product-2", "variant-2", 1, 799m, 5);

        Assert.Equal(2, cart.Items.Count);
    }

    [Fact]
    public void AddItem_Should_RejectVariantBelongingToDifferentProduct()
    {
        var cart = new Cart("customer-123");

        cart.AddItem("product-1", "variant-1", 2, 499m, 10);

        Assert.Throws<InvalidOperationException>(() =>
            cart.AddItem("product-2", "variant-1", 1, 499m, 10));
    }

    [Fact]
    public void AddItem_Should_RejectQuantityGreaterThanAvailableStock()
    {
        var cart = new Cart("customer-123");

        Assert.Throws<InvalidOperationException>(() =>
            cart.AddItem("product-1", "variant-1", 6, 499m, 5));
    }

    [Fact]
    public void AddItem_Should_RejectQuantityGreaterThanMaximumLimit()
    {
        var cart = new Cart("customer-123");

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            cart.AddItem("product-1", "variant-1", 11, 499m, 20));
    }

    [Fact]
    public void AddItem_Should_RejectZeroQuantity()
    {
        var cart = new Cart("customer-123");

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            cart.AddItem("product-1", "variant-1", 0, 499m, 10));
    }

    [Fact]
    public void AddItem_Should_RejectOutOfStockVariant()
    {
        var cart = new Cart("customer-123");

        Assert.Throws<InvalidOperationException>(() =>
            cart.AddItem("product-1", "variant-1", 1, 499m, 0));
    }

    [Fact]
    public void UpdateItemQuantity_Should_UpdateQuantity_WhenItemExists()
    {
        var cart = new Cart("customer-123");

        cart.AddItem("product-1", "variant-1", 2, 499m, 10);

        cart.UpdateItemQuantity("variant-1", 5);

        Assert.Equal(5, Assert.Single(cart.Items).Quantity);
    }

    [Fact]
    public void UpdateItemQuantity_Should_RejectQuantityGreaterThanAvailableStock()
    {
        var cart = new Cart("customer-123");

        cart.AddItem("product-1", "variant-1", 2, 499m, 5);

        Assert.Throws<InvalidOperationException>(() =>
            cart.UpdateItemQuantity("variant-1", 6));
    }

    [Fact]
    public void UpdateItemQuantity_Should_RejectUnknownVariant()
    {
        var cart = new Cart("customer-123");

        Assert.Throws<KeyNotFoundException>(() =>
            cart.UpdateItemQuantity("unknown-variant", 2));
    }

    [Fact]
    public void RemoveItem_Should_RemoveExistingItem()
    {
        var cart = new Cart("customer-123");

        cart.AddItem("product-1", "variant-1", 2, 499m, 10);

        cart.RemoveItem("variant-1");

        Assert.Empty(cart.Items);
    }

    [Fact]
    public void RemoveItem_Should_RejectUnknownVariant()
    {
        var cart = new Cart("customer-123");

        Assert.Throws<KeyNotFoundException>(() =>
            cart.RemoveItem("unknown-variant"));
    }

    [Fact]
    public void Clear_Should_RemoveAllItems()
    {
        var cart = new Cart("customer-123");

        cart.AddItem("product-1", "variant-1", 2, 499m, 10);
        cart.AddItem("product-2", "variant-2", 1, 799m, 5);

        cart.Clear();

        Assert.Empty(cart.Items);
        Assert.Equal(0, cart.TotalQuantity);
        Assert.Equal(0m, cart.TotalAmount);
    }

    [Fact]
    public void TotalQuantity_Should_ReturnSumOfAllItemQuantities()
    {
        var cart = new Cart("customer-123");

        cart.AddItem("product-1", "variant-1", 2, 499m, 10);
        cart.AddItem("product-2", "variant-2", 3, 799m, 10);

        Assert.Equal(5, cart.TotalQuantity);
    }

    [Fact]
    public void TotalAmount_Should_ReturnSumOfItemPricesMultipliedByQuantities()
    {
        var cart = new Cart("customer-123");

        cart.AddItem("product-1", "variant-1", 2, 499m, 10);
        cart.AddItem("product-2", "variant-2", 3, 799m, 10);

        Assert.Equal(3395m, cart.TotalAmount);
    }
}
