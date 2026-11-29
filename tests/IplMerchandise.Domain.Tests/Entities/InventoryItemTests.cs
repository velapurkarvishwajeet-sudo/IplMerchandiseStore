using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Domain.Tests.Entities;

public sealed class InventoryItemTests
{
    [Fact]
    public void Constructor_Should_Initialize_Inventory()
    {
        var inventory = CreateInventory(100, 20);

        Assert.Equal(100, inventory.OnHandQuantity);
        Assert.Equal(20, inventory.ReservedQuantity);
        Assert.Equal(80, inventory.SellableQuantity);
    }

    [Fact]
    public void AddStock_Should_Increase_OnHandQuantity()
    {
        var inventory = CreateInventory(100);

        inventory.AddStock(50);

        Assert.Equal(150, inventory.OnHandQuantity);
        Assert.Equal(150, inventory.SellableQuantity);
    }

    [Fact]
    public void AddStock_Should_EnforceLifetimeEditionSizeAfterStockHasBeenSold()
    {
        var inventory = new InventoryItem(
            Guid.NewGuid().ToString(), "MI", "PRODUCT-001", "VARIANT-001", 2,
            editionSize: 5, totalProducedQuantity: 5);

        inventory.RemoveStock(2);

        Assert.Throws<InvalidOperationException>(() => inventory.AddStock(1));
        Assert.Equal(0, inventory.OnHandQuantity);
        Assert.Equal(5, inventory.TotalProducedQuantity);
    }

    [Fact]
    public void AddStock_Should_RejectAdjustmentThatWouldExceedEditionSize()
    {
        var inventory = new InventoryItem(
            Guid.NewGuid().ToString(), "MI", "PRODUCT-001", "VARIANT-001", 4,
            editionSize: 10, totalProducedQuantity: 9);

        Assert.Throws<InvalidOperationException>(() => inventory.AddStock(2));
        Assert.Equal(4, inventory.OnHandQuantity);
        Assert.Equal(9, inventory.TotalProducedQuantity);
    }

    [Fact]
    public void RemoveStock_Should_Decrease_OnHandQuantity()
    {
        var inventory = CreateInventory(100);

        inventory.RemoveStock(30);

        Assert.Equal(70, inventory.OnHandQuantity);
    }

    [Fact]
    public void RemoveStock_Should_Not_Remove_ReservedQuantity()
    {
        var inventory = CreateInventory(100, 40);

        inventory.RemoveStock(60);

        Assert.Equal(40, inventory.OnHandQuantity);
        Assert.Equal(40, inventory.ReservedQuantity);
        Assert.Equal(0, inventory.SellableQuantity);
    }

    [Fact]
    public void RemoveStock_Should_Throw_When_Quantity_Exceeds_SellableStock()
    {
        var inventory = CreateInventory(100, 40);

        Assert.Throws<InvalidOperationException>(
            () => inventory.RemoveStock(61));
    }

    [Fact]
    public void ReserveStock_Should_Increase_ReservedQuantity()
    {
        var inventory = CreateInventory(100);

        inventory.ReserveStock(30);

        Assert.Equal(30, inventory.ReservedQuantity);
        Assert.Equal(70, inventory.SellableQuantity);
    }

    [Fact]
    public void ReserveStock_Should_Throw_When_Stock_Is_Insufficient()
    {
        var inventory = CreateInventory(100, 80);

        Assert.Throws<InvalidOperationException>(
            () => inventory.ReserveStock(21));
    }

    [Fact]
    public void ReleaseReservation_Should_Decrease_ReservedQuantity()
    {
        var inventory = CreateInventory(100, 40);

        inventory.ReleaseReservation(20);

        Assert.Equal(20, inventory.ReservedQuantity);
        Assert.Equal(80, inventory.SellableQuantity);
    }

    [Fact]
    public void ReleaseReservation_Should_Throw_When_Quantity_Exceeds_ReservedStock()
    {
        var inventory = CreateInventory(100, 20);

        Assert.Throws<InvalidOperationException>(
            () => inventory.ReleaseReservation(21));
    }

    [Fact]
    public void CommitReservation_Should_Decrease_OnHand_And_ReservedQuantity()
    {
        var inventory = CreateInventory(100, 40);

        inventory.CommitReservation(30);

        Assert.Equal(70, inventory.OnHandQuantity);
        Assert.Equal(10, inventory.ReservedQuantity);
        Assert.Equal(60, inventory.SellableQuantity);
    }

    [Fact]
    public void CommitReservation_Should_Throw_When_Quantity_Exceeds_ReservedStock()
    {
        var inventory = CreateInventory(100, 20);

        Assert.Throws<InvalidOperationException>(
            () => inventory.CommitReservation(21));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void StockOperations_Should_Reject_NonPositive_Quantity(int quantity)
    {
        var inventory = CreateInventory(100);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => inventory.AddStock(quantity));

        Assert.Throws<ArgumentOutOfRangeException>(
            () => inventory.RemoveStock(quantity));

        Assert.Throws<ArgumentOutOfRangeException>(
            () => inventory.ReserveStock(quantity));

        Assert.Throws<ArgumentOutOfRangeException>(
            () => inventory.ReleaseReservation(quantity));

        Assert.Throws<ArgumentOutOfRangeException>(
            () => inventory.CommitReservation(quantity));
    }

    [Fact]
    public void Constructor_Should_Reject_ProducedQuantityAboveEditionSize()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new InventoryItem("INV", "MI", "PRODUCT", "VARIANT", 1, editionSize: 5, totalProducedQuantity: 6));
    }

    [Fact]
    public void Constructor_Should_Reject_Negative_OnHandQuantity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateInventory(-1));
    }

    [Fact]
    public void Constructor_Should_Reject_ReservedQuantity_Greater_Than_OnHand()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateInventory(10, 11));
    }

    private static InventoryItem CreateInventory(
        int onHandQuantity,
        int reservedQuantity = 0)
    {
        return new InventoryItem(
            Guid.NewGuid().ToString(),
            "MI",
            "PRODUCT-001",
            "VARIANT-001",
            onHandQuantity,
            reservedQuantity);
    }
}
