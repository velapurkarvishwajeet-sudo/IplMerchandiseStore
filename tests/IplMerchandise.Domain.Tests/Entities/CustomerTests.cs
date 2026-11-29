
using IplMerchandise.Domain.Entities;
using Xunit;

namespace IplMerchandise.Domain.Tests.Entities;

public sealed class CustomerTests
{
    [Fact]
    public void Constructor_Should_Create_Customer()
    {
        var customer = CreateCustomer();

        Assert.Equal("CUSTOMER-001", customer.Id);
        Assert.Equal("IDENTITY-001", customer.IdentityUserId);
        Assert.Equal("John Doe", customer.FullName);
        Assert.Equal("9876543210", customer.PhoneNumber);
        Assert.True(customer.IsActive);
        Assert.Empty(customer.Addresses);
        Assert.NotEqual(default, customer.CreatedAtUtc);
    }

    [Fact]
    public void Constructor_Should_Reject_Empty_IdentityUserId()
    {
        Assert.Throws<ArgumentException>(() =>
            new Customer(
                "CUSTOMER-001",
                "",
                "John Doe"));
    }

    [Fact]
    public void Constructor_Should_Reject_Empty_FullName()
    {
        Assert.Throws<ArgumentException>(() =>
            new Customer(
                "CUSTOMER-001",
                "IDENTITY-001",
                ""));
    }

    [Fact]
    public void Constructor_Should_Allow_Optional_PhoneNumber()
    {
        var customer = new Customer(
            "CUSTOMER-001",
            "IDENTITY-001",
            "John Doe");

        Assert.Null(customer.PhoneNumber);
    }

    [Fact]
    public void Constructor_Should_NormalizeIndianPhoneWithCountryCode()
    {
        var customer = new Customer("CUSTOMER-001", "IDENTITY-001", "John Doe", "+91 9876543210");

        Assert.Equal("9876543210", customer.PhoneNumber);
    }

    [Theory]
    [InlineData("1234567890")]
    [InlineData("+1 2125551212")]
    [InlineData("98765abc10")]
    public void Constructor_Should_RejectInvalidIndianPhone(string phoneNumber)
    {
        Assert.Throws<ArgumentException>(() =>
            new Customer("CUSTOMER-001", "IDENTITY-001", "John Doe", phoneNumber));
    }

    [Fact]
    public void UpdateProfile_Should_Update_Customer_Details()
    {
        var customer = CreateCustomer();

        customer.UpdateProfile(
            "Jane Doe",
            "9999999999");

        Assert.Equal("Jane Doe", customer.FullName);
        Assert.Equal("9999999999", customer.PhoneNumber);
    }

    [Fact]
    public void UpdateProfile_Should_Clear_PhoneNumber_When_Null()
    {
        var customer = CreateCustomer();

        customer.UpdateProfile("John Doe", null);

        Assert.Null(customer.PhoneNumber);
    }

    [Fact]
    public void AddAddress_Should_Add_First_Address_As_Default()
    {
        var customer = CreateCustomer();
        var address = CreateAddress("ADDRESS-001");

        customer.AddAddress(address);

        Assert.Single(customer.Addresses);
        Assert.True(customer.Addresses.First().IsDefault);
    }

    [Fact]
    public void AddAddress_Should_Not_Allow_Duplicate_Address_Id()
    {
        var customer = CreateCustomer();

        customer.AddAddress(CreateAddress("ADDRESS-001"));

        Assert.Throws<InvalidOperationException>(() =>
            customer.AddAddress(CreateAddress("ADDRESS-001")));
    }

    [Fact]
    public void AddAddress_Should_Keep_Only_One_Default_Address()
    {
        var customer = CreateCustomer();

        customer.AddAddress(CreateAddress("ADDRESS-001"));

        customer.AddAddress(
            CreateAddress("ADDRESS-002", isDefault: true));

        Assert.False(customer.Addresses
            .First(address => address.Id == "ADDRESS-001").IsDefault);

        Assert.True(customer.Addresses
            .First(address => address.Id == "ADDRESS-002").IsDefault);
    }

    [Fact]
    public void SetDefaultAddress_Should_Change_Default_Address()
    {
        var customer = CreateCustomer();

        customer.AddAddress(CreateAddress("ADDRESS-001"));
        customer.AddAddress(CreateAddress("ADDRESS-002"));

        customer.SetDefaultAddress("ADDRESS-002");

        Assert.False(customer.Addresses
            .First(address => address.Id == "ADDRESS-001").IsDefault);

        Assert.True(customer.Addresses
            .First(address => address.Id == "ADDRESS-002").IsDefault);
    }

    [Fact]
    public void SetDefaultAddress_Should_Reject_Unknown_Address()
    {
        var customer = CreateCustomer();

        Assert.Throws<InvalidOperationException>(() =>
            customer.SetDefaultAddress("UNKNOWN"));
    }

    [Fact]
    public void UpdateAddress_Should_Update_Existing_Address()
    {
        var customer = CreateCustomer();

        customer.AddAddress(CreateAddress("ADDRESS-001"));

        customer.UpdateAddress(
            "ADDRESS-001",
            "Flat 202",
            null,
            "Bengaluru",
            "KA",
            "560001");

        var address = customer.Addresses.First();

        Assert.Equal("Flat 202", address.AddressLine1);
        Assert.Equal("Bengaluru", address.City);
        Assert.Equal("KA", address.StateCode);
    }

    [Fact]
    public void RemoveAddress_Should_Remove_Address()
    {
        var customer = CreateCustomer();

        customer.AddAddress(CreateAddress("ADDRESS-001"));
        customer.AddAddress(CreateAddress("ADDRESS-002"));

        customer.RemoveAddress("ADDRESS-002");

        Assert.Single(customer.Addresses);
        Assert.DoesNotContain(
            customer.Addresses,
            address => address.Id == "ADDRESS-002");
    }

    [Fact]
    public void RemoveDefaultAddress_Should_Promote_Next_Address()
    {
        var customer = CreateCustomer();

        customer.AddAddress(CreateAddress("ADDRESS-001"));
        customer.AddAddress(CreateAddress("ADDRESS-002"));

        customer.RemoveAddress("ADDRESS-001");

        Assert.Single(customer.Addresses);
        Assert.True(customer.Addresses.First().IsDefault);
        Assert.Equal("ADDRESS-002", customer.Addresses.First().Id);
    }

    [Fact]
    public void RemoveAddress_Should_Reject_Unknown_Address()
    {
        var customer = CreateCustomer();

        Assert.Throws<InvalidOperationException>(() =>
            customer.RemoveAddress("UNKNOWN"));
    }

    [Fact]
    public void Activate_Should_Activate_Customer()
    {
        var customer = new Customer(
            "CUSTOMER-001",
            "IDENTITY-001",
            "John Doe",
            isActive: false);

        customer.Activate();

        Assert.True(customer.IsActive);
    }

    [Fact]
    public void Deactivate_Should_Deactivate_Customer()
    {
        var customer = CreateCustomer();

        customer.Deactivate();

        Assert.False(customer.IsActive);
    }

    private static Customer CreateCustomer()
    {
        return new Customer(
            "CUSTOMER-001",
            "IDENTITY-001",
            "John Doe",
            "9876543210");
    }

    private static CustomerAddress CreateAddress(
        string id,
        bool isDefault = false)
    {
        return new CustomerAddress(
            id,
            "Flat 101",
            null,
            "Miyapur",
            "TS",
            "500049",
            isDefault);
    }
}
