using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Domain.Tests.Entities;

public sealed class OrderShippingAddressTests
{
    [Fact]
    public void Constructor_Should_CreateIndiaAddressSnapshot()
    {
        var address = new OrderShippingAddress("Test Customer", "9876543210", "1 Stadium Road", "Near Gate", "Mumbai", "mh", "400001");

        Assert.Equal("India", address.Country);
        Assert.Equal("MH", address.StateCode);
        Assert.Equal("400001", address.PostalCode);
        Assert.Equal("9876543210", address.PhoneNumber);
    }

    [Fact]
    public void Constructor_Should_NormalizeCountryCodeAndStateAlias()
    {
        var address = new OrderShippingAddress("Test Customer", "+91 9876543210", "1 Stadium Road", null, "Bhubaneswar", "OR", "751001");

        Assert.Equal("9876543210", address.PhoneNumber);
        Assert.Equal("OD", address.StateCode);
    }

    [Fact]
    public void Constructor_Should_RejectInvalidIndianPhone()
    {
        Assert.Throws<ArgumentException>(() =>
            new OrderShippingAddress("Test Customer", "1234567890", "1 Stadium Road", null, "Mumbai", "MH", "400001"));
    }

    [Fact]
    public void Constructor_Should_RejectInvalidPinCode()
    {
        Assert.Throws<ArgumentException>(() =>
            new OrderShippingAddress("Test Customer", "9876543210", "1 Stadium Road", null, "Mumbai", "MH", "012345"));
    }
}
