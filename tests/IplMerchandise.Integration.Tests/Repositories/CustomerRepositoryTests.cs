using IplMerchandise.Domain.Entities;
using IplMerchandise.Infrastructure.Repositories;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Configuration;

namespace IplMerchandise.Integration.Tests.Repositories;

public class CustomerRepositoryTests
{
    private const string DatabaseName = "IplMerchandiseStore";

    private static (CosmosClient Client, CustomerRepository Repository)
        CreateRepository()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<CustomerRepositoryTests>()
            .Build();

        var connectionString =
            configuration.GetConnectionString("CosmosDb");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Cosmos DB connection string is missing from User Secrets.");
        }

        var client = new CosmosClient(
            connectionString,
            new CosmosClientOptions
            {
                ConnectionMode = ConnectionMode.Gateway
            });

        return (client, new CustomerRepository(client, DatabaseName));
    }

    [Fact]
    public async Task AddAsync_Should_Create_And_Retrieve_Customer()
    {
        var (client, repository) = CreateRepository();
        using (client)
        {
            var customer = new Customer(
                Guid.NewGuid().ToString(),
                $"identity-{Guid.NewGuid():N}",
                "Test Customer",
                "9876543210");

            await repository.AddAsync(customer);

            var result = await repository.GetByIdAsync(customer.Id);

            Assert.NotNull(result);
            Assert.Equal(customer.Id, result.Id);
            Assert.Equal(customer.IdentityUserId, result.IdentityUserId);
            Assert.Equal("Test Customer", result.FullName);
            Assert.Equal("9876543210", result.PhoneNumber);
            Assert.Equal(customer.CreatedAtUtc, result.CreatedAtUtc);
        }
    }

    [Fact]
    public async Task GetByIdentityUserIdAsync_Should_Return_Customer()
    {
        var (client, repository) = CreateRepository();
        using (client)
        {
            var identityUserId = $"identity-{Guid.NewGuid():N}";

            var customer = new Customer(
                Guid.NewGuid().ToString(),
                identityUserId,
                "Identity Test Customer");

            await repository.AddAsync(customer);

            var result =
                await repository.GetByIdentityUserIdAsync(identityUserId);

            Assert.NotNull(result);
            Assert.Equal(customer.Id, result.Id);
            Assert.Equal(identityUserId, result.IdentityUserId);
        }
    }

    [Fact]
    public async Task GetByIdAsync_Should_Return_Null_When_Customer_Does_Not_Exist()
    {
        var (client, repository) = CreateRepository();
        using (client)
        {
            var result =
                await repository.GetByIdAsync(Guid.NewGuid().ToString());

            Assert.Null(result);
        }
    }

    [Fact]
    public async Task SaveAsync_Should_Persist_Profile_And_Addresses()
    {
        var (client, repository) = CreateRepository();
        using (client)
        {
            var customer = new Customer(
                Guid.NewGuid().ToString(),
                $"identity-{Guid.NewGuid():N}",
                "Original Name");

            await repository.AddAsync(customer);

            customer.UpdateProfile("Updated Name", "9876543210");

            customer.AddAddress(new CustomerAddress(
                Guid.NewGuid().ToString(),
                "House 101",
                "Main Road",
                "Hyderabad",
                "TS",
                "500050"));

            customer.AddAddress(new CustomerAddress(
                Guid.NewGuid().ToString(),
                "Flat 202",
                null,
                "Hyderabad",
                "TS",
                "500081"));

            customer.SetDefaultAddress(customer.Addresses.Last().Id);

            await repository.SaveAsync(customer);

            var result = await repository.GetByIdAsync(customer.Id);

            Assert.NotNull(result);
            Assert.Equal("Updated Name", result.FullName);
            Assert.Equal("9876543210", result.PhoneNumber);
            Assert.Equal(customer.CreatedAtUtc, result.CreatedAtUtc);
            Assert.Equal(2, result.Addresses.Count);

            Assert.Single(result.Addresses.Where(address => address.IsDefault));
            Assert.Equal(
                customer.Addresses.Last().Id,
                result.Addresses.Single(address => address.IsDefault).Id);
        }
    }

    [Fact]
    public async Task ExistsByIdentityUserIdAsync_Should_Return_True_When_Customer_Exists()
    {
        var (client, repository) = CreateRepository();
        using (client)
        {
            var identityUserId = $"identity-{Guid.NewGuid():N}";

            var customer = new Customer(
                Guid.NewGuid().ToString(),
                identityUserId,
                "Existence Test Customer");

            await repository.AddAsync(customer);

            var exists =
                await repository.ExistsByIdentityUserIdAsync(identityUserId);

            Assert.True(exists);
        }
    }
}
