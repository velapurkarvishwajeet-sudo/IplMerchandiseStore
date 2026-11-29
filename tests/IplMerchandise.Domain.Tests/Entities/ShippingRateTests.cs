using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Domain.Tests.Entities;

public sealed class ShippingRateTests
{
    [Fact]
    public void Constructor_Should_CreateActiveRate()
    {
        var rate = new ShippingRate("MH", 49.50m, "Maharashtra");

        Assert.Equal("MH", rate.StateCode);
        Assert.Equal(49.50m, rate.ShippingCharge);
        Assert.Equal("Maharashtra", rate.StateName);
        Assert.True(rate.IsActive);
    }

    [Fact]
    public void Constructor_Should_NormalizeLegacyStateCodeAlias()
    {
        var rate = new ShippingRate("OR", 49m);

        Assert.Equal("OD", rate.StateCode);
    }

    [Fact]
    public void Activate_Should_ReactiveRate()
    {
        var rate = new ShippingRate("MH", 49m, isActive: false);

        rate.Activate();

        Assert.True(rate.IsActive);
    }

    [Fact]
    public void Constructor_Should_RejectNegativeCharge()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ShippingRate("MH", -1m));
    }

    [Fact]
    public void Constructor_Should_RejectInvalidStateCode()
    {
        Assert.Throws<ArgumentException>(() => new ShippingRate("XX", 49m));
    }

    [Fact]
    public void Update_Should_ChangeChargeAndName()
    {
        var rate = new ShippingRate("MH", 49m);

        rate.Update(79m, "Maharashtra");

        Assert.Equal(79m, rate.ShippingCharge);
        Assert.Equal("Maharashtra", rate.StateName);
    }

    [Fact]
    public void Deactivate_Should_DeactivateRate()
    {
        var rate = new ShippingRate("MH", 49m);

        rate.Deactivate();

        Assert.False(rate.IsActive);
    }
}
