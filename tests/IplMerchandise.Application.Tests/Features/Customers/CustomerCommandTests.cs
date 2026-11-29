
using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Application.Features.Customers.Commands;
using IplMerchandise.Application.Features.Customers.Commands.SetDefaultCustomerAddress;
using IplMerchandise.Application.Features.Customers.Queries;
using IplMerchandise.Domain.Entities;

namespace IplMerchandise.Application.Tests.Features.Customers;

public sealed class CustomerCommandTests
{
    [Fact]
    public async Task CreateCustomer_Should_Create_Profile()
    {
        var repository = new FakeCustomerRepository();
        var handler = new CreateCustomerCommandHandler(repository);

        var customerId = await handler.Handle(
            new CreateCustomerCommand(
                "IDENTITY-001",
                "John Doe",
                "9876543210"));

        var customer = await repository.GetByIdAsync(customerId);

        Assert.NotNull(customer);
        Assert.Equal("IDENTITY-001", customer.IdentityUserId);
        Assert.Equal("John Doe", customer.FullName);
        Assert.Equal("9876543210", customer.PhoneNumber);
    }

    [Fact]
    public async Task CreateCustomer_Should_Reject_Duplicate_IdentityUserId()
    {
        var repository = new FakeCustomerRepository();
        var handler = new CreateCustomerCommandHandler(repository);

        await handler.Handle(
            new CreateCustomerCommand(
                "IDENTITY-001",
                "John Doe",
                null));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(
                new CreateCustomerCommand(
                    "IDENTITY-001",
                    "Jane Doe",
                    null)));
    }

    [Fact]
    public async Task CreateCustomer_Should_Reject_Null_Command()
    {
        var handler = new CreateCustomerCommandHandler(
            new FakeCustomerRepository());

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            handler.Handle(null!));
    }

    [Fact]
    public async Task UpdateCustomerProfile_Should_Update_Profile()
    {
        var repository = new FakeCustomerRepository();
        var customer = CreateCustomer();

        await repository.AddAsync(customer);

        var handler = new UpdateCustomerProfileCommandHandler(repository);

        await handler.Handle(
            new UpdateCustomerProfileCommand(
                "IDENTITY-001",
                "Jane Doe",
                "9999999999"));

        var result = await repository.GetByIdentityUserIdAsync(
            "IDENTITY-001");

        Assert.NotNull(result);
        Assert.Equal("Jane Doe", result.FullName);
        Assert.Equal("9999999999", result.PhoneNumber);
    }

    [Fact]
    public async Task UpdateCustomerProfile_Should_Reject_Unknown_Customer()
    {
        var handler = new UpdateCustomerProfileCommandHandler(
            new FakeCustomerRepository());

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            handler.Handle(
                new UpdateCustomerProfileCommand(
                    "UNKNOWN",
                    "Jane Doe",
                    null)));
    }

    [Fact]
    public async Task AddCustomerAddress_Should_Add_Address()
    {
        var repository = new FakeCustomerRepository();
        await repository.AddAsync(CreateCustomer());

        var handler = new AddCustomerAddressCommandHandler(repository);

        var addressId = await handler.Handle(
            new AddCustomerAddressCommand(
                "IDENTITY-001",
                "Flat 101",
                null,
                "Hyderabad",
                "TS",
                "500049"));

        var customer = await repository.GetByIdentityUserIdAsync(
            "IDENTITY-001");

        Assert.NotNull(customer);
        Assert.Single(customer.Addresses);
        Assert.Equal(addressId, customer.Addresses.First().Id);
        Assert.True(customer.Addresses.First().IsDefault);
    }

    [Fact]
    public async Task AddCustomerAddress_Should_Reject_Inactive_Customer()
    {
        var repository = new FakeCustomerRepository();

        var customer = new Customer(
            "CUSTOMER-001",
            "IDENTITY-001",
            "John Doe",
            isActive: false);

        await repository.AddAsync(customer);

        var handler = new AddCustomerAddressCommandHandler(repository);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(
                new AddCustomerAddressCommand(
                    "IDENTITY-001",
                    "Flat 101",
                    null,
                    "Hyderabad",
                    "TS",
                    "500049")));
    }

    [Fact]
    public async Task UpdateCustomerAddress_Should_Update_Address()
    {
        var repository = new FakeCustomerRepository();
        var customer = CreateCustomer();

        customer.AddAddress(CreateAddress("ADDRESS-001"));
        await repository.AddAsync(customer);

        var handler = new UpdateCustomerAddressCommandHandler(repository);

        await handler.Handle(
            new UpdateCustomerAddressCommand(
                "IDENTITY-001",
                "ADDRESS-001",
                "Flat 202",
                null,
                "Bengaluru",
                "KA",
                "560001"));

        var result = await repository.GetByIdentityUserIdAsync(
            "IDENTITY-001");

        Assert.NotNull(result);
        Assert.Equal("Flat 202", result.Addresses.First().AddressLine1);
        Assert.Equal("Bengaluru", result.Addresses.First().City);
    }

    [Fact]
    public async Task SetDefaultCustomerAddress_Should_Change_Default()
    {
        var repository = new FakeCustomerRepository();
        var customer = CreateCustomer();

        customer.AddAddress(CreateAddress("ADDRESS-001"));
        customer.AddAddress(CreateAddress("ADDRESS-002"));

        await repository.AddAsync(customer);

        var handler = new SetDefaultCustomerAddressCommandHandler(repository);

        await handler.Handle(
            new SetDefaultCustomerAddressCommand(
                "IDENTITY-001",
                "ADDRESS-002"));

        var result = await repository.GetByIdentityUserIdAsync(
            "IDENTITY-001");

        Assert.NotNull(result);
        Assert.False(result.Addresses.First(
            address => address.Id == "ADDRESS-001").IsDefault);

        Assert.True(result.Addresses.First(
            address => address.Id == "ADDRESS-002").IsDefault);
    }

    [Fact]
    public async Task RemoveCustomerAddress_Should_Remove_Address()
    {
        var repository = new FakeCustomerRepository();
        var customer = CreateCustomer();

        customer.AddAddress(CreateAddress("ADDRESS-001"));
        customer.AddAddress(CreateAddress("ADDRESS-002"));

        await repository.AddAsync(customer);

        var handler = new RemoveCustomerAddressCommandHandler(repository);

        await handler.Handle(
            new RemoveCustomerAddressCommand(
                "IDENTITY-001",
                "ADDRESS-001"));

        var result = await repository.GetByIdentityUserIdAsync(
            "IDENTITY-001");

        Assert.NotNull(result);
        Assert.Single(result.Addresses);
        Assert.Equal("ADDRESS-002", result.Addresses.First().Id);
        Assert.True(result.Addresses.First().IsDefault);
    }

    [Fact]
    public async Task GetCustomerByIdentityUserId_Should_Return_Customer()
    {
        var repository = new FakeCustomerRepository();
        var customer = CreateCustomer();

        await repository.AddAsync(customer);

        var handler =
            new GetCustomerByIdentityUserIdQueryHandler(repository);

        var result = await handler.Handle(
            new GetCustomerByIdentityUserIdQuery("IDENTITY-001"));

        Assert.NotNull(result);
        Assert.Equal(customer.Id, result.Id);
    }

    [Fact]
    public async Task GetCustomerByIdentityUserId_Should_Return_Null_When_Not_Found()
    {
        var handler = new GetCustomerByIdentityUserIdQueryHandler(
            new FakeCustomerRepository());

        var result = await handler.Handle(
            new GetCustomerByIdentityUserIdQuery("UNKNOWN"));

        Assert.Null(result);
    }

    private static Customer CreateCustomer()
    {
        return new Customer(
            "CUSTOMER-001",
            "IDENTITY-001",
            "John Doe",
            "9876543210");
    }

    private static CustomerAddress CreateAddress(string id)
    {
        return new CustomerAddress(
            id,
            "Flat 101",
            null,
            "Miyapur",
            "TS",
            "500049");
    }

    private sealed class FakeCustomerRepository : ICustomerRepository
    {
        private readonly List<Customer> _customers = [];

        public Task<bool> ExistsByIdentityUserIdAsync(
            string identityUserId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                _customers.Any(customer =>
                    customer.IdentityUserId == identityUserId));
        }

        public Task AddAsync(
            Customer customer,
            CancellationToken cancellationToken = default)
        {
            _customers.Add(customer);
            return Task.CompletedTask;
        }

        public Task<Customer?> GetByIdAsync(
            string customerId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                _customers.FirstOrDefault(customer =>
                    customer.Id == customerId));
        }

        public Task<Customer?> GetByIdentityUserIdAsync(
            string identityUserId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                _customers.FirstOrDefault(customer =>
                    customer.IdentityUserId == identityUserId));
        }

        public Task SaveAsync(
            Customer customer,
            CancellationToken cancellationToken = default)
        {
            var index = _customers.FindIndex(existing =>
                existing.Id == customer.Id);

            if (index < 0)
            {
                throw new KeyNotFoundException("Customer was not found.");
            }

            _customers[index] = customer;

            return Task.CompletedTask;
        }
    }
}
