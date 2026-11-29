
using IplMerchandise.Domain.Entities;
using IplMerchandise.Domain.Enums;
using Xunit;

namespace IplMerchandise.Domain.Tests.Entities;

public sealed class InventoryAuditTests
{
    [Fact]
    public void Constructor_Should_Create_Valid_Audit_Record()
    {
        var audit = CreateAudit(100, 150);

        Assert.Equal(100, audit.PreviousQuantity);
        Assert.Equal(150, audit.NewQuantity);
        Assert.Equal(InventoryChangeReason.Purchase, audit.ChangeReason);
        Assert.Equal("admin-001", audit.ChangedBy);
    }

    [Fact]
    public void Constructor_Should_Reject_Negative_PreviousQuantity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateAudit(-1, 100));
    }

    [Fact]
    public void Constructor_Should_Reject_Negative_NewQuantity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateAudit(100, -1));
    }

    [Fact]
    public void Constructor_Should_Reject_Unchanged_Quantities()
    {
        Assert.Throws<ArgumentException>(
            () => CreateAudit(100, 100));
    }

    [Fact]
    public void Constructor_Should_Reject_Invalid_ChangeReason()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new InventoryAudit(
                Guid.NewGuid().ToString(),
                "MI",
                "PRODUCT-001",
                "VARIANT-001",
                100,
                150,
                (InventoryChangeReason)999,
                "admin-001"));
    }

    [Fact]
    public void Constructor_Should_Trim_Optional_Values()
    {
        var audit = new InventoryAudit(
            Guid.NewGuid().ToString(),
            "MI",
            "PRODUCT-001",
            "VARIANT-001",
            100,
            150,
            InventoryChangeReason.ManualAdjustment,
            "admin-001",
            "  Stock correction  ",
            "  REF-001  ");

        Assert.Equal("Stock correction", audit.Remarks);
        Assert.Equal("REF-001", audit.ReferenceId);
    }

    [Fact]
    public void Audit_Properties_Should_Not_Have_Public_Setters()
    {
        var audit = CreateAudit(100, 150);

        var property = typeof(InventoryAudit)
            .GetProperty(nameof(InventoryAudit.NewQuantity));

        Assert.NotNull(property);
        Assert.False(property!.SetMethod!.IsPublic);

        Assert.Equal(150, audit.NewQuantity);
    }

    private static InventoryAudit CreateAudit(
        int previousQuantity,
        int newQuantity)
    {
        return new InventoryAudit(
            Guid.NewGuid().ToString(),
            "MI",
            "PRODUCT-001",
            "VARIANT-001",
            previousQuantity,
            newQuantity,
            InventoryChangeReason.Purchase,
            "admin-001");
    }
}
