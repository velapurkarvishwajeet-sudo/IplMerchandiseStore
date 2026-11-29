using IplMerchandise.Domain.Entities;
using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Domain.Tests.Entities;

public sealed class PriceAuditTests
{
    [Fact]
    public void Constructor_Should_RecordPriceChange()
    {
        var audit = new PriceAudit("MI", "PRODUCT-1", 999m, 1099m, PriceChangeReason.AdministrativeUpdate, "VARIANT-1", "ADMIN-1");

        Assert.Equal("MI", audit.FranchiseId);
        Assert.Equal("PRODUCT-1", audit.ProductId);
        Assert.Equal("VARIANT-1", audit.VariantId);
        Assert.Equal(999m, audit.PreviousPrice);
        Assert.Equal(1099m, audit.NewPrice);
        Assert.Equal("ADMIN-1", audit.ChangedBy);
    }

    [Fact]
    public void Constructor_Should_RejectNonPositivePrice()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PriceAudit("MI", "PRODUCT-1", 0m, 1099m, PriceChangeReason.AdministrativeUpdate));
    }
}
