
using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Domain.Tests.Entities;

public sealed class CustomerAddressTests
{
    [Fact]
    public void Constructor_Should_Create_Address()
    {
        var address = CreateAddress();

        Assert.Equal("ADDRESS-001", address.Id);
        Assert.Equal("Flat 101", address.AddressLine1);
        Assert.Equal("Miyapur", address.City);
        Assert.Equal("TS", address.StateCode);
        Assert.Equal("500049", address.PostalCode);
        Assert.False(address.IsDefault);
    }

    [Fact]
    public void Constructor_Should_Reject_Empty_Id()
    {
        Assert.Throws<ArgumentException>(() =>
            new CustomerAddress(
                "",
                "Flat 101",
                null,
                "Hyderabad",
                "TS",
                "500049"));
    }

    [Fact]
    public void Constructor_Should_Reject_Empty_AddressLine1()
    {
        Assert.Throws<ArgumentException>(() =>
            new CustomerAddress(
                "ADDRESS-001",
                "",
                null,
                "Hyderabad",
                "TS",
                "500049"));
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("1234567")]
    [InlineData("012345")]
    [InlineData("ABCDEF")]
    [InlineData("１２３４５６")]
    public void Constructor_Should_Reject_Invalid_PostalCode(
        string postalCode)
    {
        Assert.Throws<ArgumentException>(() =>
            new CustomerAddress(
                "ADDRESS-001",
                "Flat 101",
                null,
                "Hyderabad",
                "TS",
                postalCode));
    }

    [Fact]
    public void Constructor_Should_Reject_Unknown_State_Code()
    {
        Assert.Throws<ArgumentException>(() =>
            new CustomerAddress("ADDRESS-001", "Flat 101", null, "Mumbai", "XX", "400001"));
    }

    [Fact]
    public void Constructor_Should_Normalize_Address_Values()
    {
        var address = new CustomerAddress(
            " ADDRESS-001 ",
            " Flat 101 ",
            " Near Metro ",
            " Hyderabad ",
            " ts ",
            "500049");

        Assert.Equal("ADDRESS-001", address.Id);
        Assert.Equal("Flat 101", address.AddressLine1);
        Assert.Equal("Near Metro", address.AddressLine2);
        Assert.Equal("Hyderabad", address.City);
        Assert.Equal("TS", address.StateCode);
    }

    [Fact]
    public void UpdateDetails_Should_Update_Address()
    {
        var address = CreateAddress();

        address.UpdateDetails(
            "Villa 10",
            "Near Main Road",
            "Bengaluru",
            "KA",
            "560001");

        Assert.Equal("Villa 10", address.AddressLine1);
        Assert.Equal("Near Main Road", address.AddressLine2);
        Assert.Equal("Bengaluru", address.City);
        Assert.Equal("KA", address.StateCode);
        Assert.Equal("560001", address.PostalCode);
    }

    [Fact]
    public void UpdateDetails_Should_Reject_Invalid_PostalCode()
    {
        var address = CreateAddress();

        Assert.Throws<ArgumentException>(() =>
            address.UpdateDetails(
                "Villa 10",
                null,
                "Hyderabad",
                "TS",
                "123"));
    }

    [Fact]
    public void SetDefault_Should_Update_Default_Status()
    {
        var address = CreateAddress();

        address.SetDefault(true);

        Assert.True(address.IsDefault);
    }

    private static CustomerAddress CreateAddress()
    {
        return new CustomerAddress(
            "ADDRESS-001",
            "Flat 101",
            null,
            "Miyapur",
            "TS",
            "500049");
    }
}
