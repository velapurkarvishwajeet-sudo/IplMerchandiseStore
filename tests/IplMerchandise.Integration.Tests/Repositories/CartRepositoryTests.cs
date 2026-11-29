
using IplMerchandise.Domain.Entities;
using IplMerchandise.Infrastructure.Repositories;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Configuration;

namespace IplMerchandise.Integration.Tests.Repositories;

public sealed class CartRepositoryTests : IDisposable
{
    private const string DatabaseName = "IplMerchandiseStore";
    private const string ContainerName = "Carts";

    private readonly CosmosClient _cosmosClient;
    private readonly CartRepository _repository;
    private readonly Container _container;

    public CartRepositoryTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<CartRepositoryTests>()
            .Build();

        var connectionString =
            configuration.GetConnectionString("CosmosDb");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Cosmos DB connection string is not configured in User Secrets.");
        }

        _cosmosClient = new CosmosClient(
            connectionString,
            new CosmosClientOptions
            {
                ConnectionMode = ConnectionMode.Gateway
            });

        _repository = new CartRepository(
            _cosmosClient,
            DatabaseName);

        _container = _cosmosClient
            .GetDatabase(DatabaseName)
            .GetContainer(ContainerName);
    }

    [Fact]
    public async Task Should_Create_Cart_And_Retrieve_It_By_CustomerId()
    {
        var customerId = Guid.NewGuid().ToString();
        var cart = CreateCart(customerId);

        try
        {
            cart.AddItem(
                "PRODUCT-001",
                "VARIANT-001",
                2,
                1999m,
                10);

            await _repository.AddAsync(cart);

            var result = await _repository.GetByCustomerIdAsync(customerId);

            Assert.NotNull(result);
            Assert.Equal(cart.Id, result.Id);
            Assert.Equal(customerId, result.CustomerId);
            Assert.Single(result.Items);
            Assert.Equal(2, result.TotalQuantity);
            Assert.Equal(3998m, result.TotalAmount);
        }
        finally
        {
            await DeleteCartAsync(cart.Id, customerId);
        }
    }

    [Fact]
    public async Task Should_Return_Null_When_Cart_Does_Not_Exist()
    {
        var customerId = Guid.NewGuid().ToString();

        var result = await _repository.GetByCustomerIdAsync(customerId);

        Assert.Null(result);
    }

    [Fact]
    public async Task Should_Update_Existing_Cart()
    {
        var customerId = Guid.NewGuid().ToString();
        var cart = CreateCart(customerId);

        try
        {
            cart.AddItem(
                "PRODUCT-001",
                "VARIANT-001",
                2,
                1999m,
                10);

            await _repository.AddAsync(cart);

            cart.UpdateItemQuantity("VARIANT-001", 4);

            await _repository.SaveAsync(cart);

            var result = await _repository.GetByCustomerIdAsync(customerId);

            Assert.NotNull(result);
            Assert.Equal(4, result.TotalQuantity);
            Assert.Equal(7996m, result.TotalAmount);

            var savedItem = Assert.Single(result.Items);
            Assert.Equal(4, savedItem.Quantity);
        }
        finally
        {
            await DeleteCartAsync(cart.Id, customerId);
        }
    }

    [Fact]
    public async Task Should_Persist_An_Empty_Cart_After_Clear()
    {
        var customerId = Guid.NewGuid().ToString();
        var cart = CreateCart(customerId);

        try
        {
            cart.AddItem("PRODUCT-001", "VARIANT-001", 1, 1999m, 10);
            await _repository.AddAsync(cart);

            var persistedCart = await _repository.GetByCustomerIdAsync(customerId);
            Assert.NotNull(persistedCart);

            persistedCart.Clear();
            await _repository.SaveAsync(persistedCart);

            var clearedCart = await _repository.GetByCustomerIdAsync(customerId);
            Assert.NotNull(clearedCart);
            Assert.Empty(clearedCart.Items);
            Assert.Equal(0, clearedCart.TotalQuantity);
            Assert.Equal(0m, clearedCart.TotalAmount);
        }
        finally
        {
            await DeleteCartAsync(cart.Id, customerId);
        }
    }

    [Fact]
    public async Task Should_Preserve_Item_Price_And_Inventory_Snapshots()
    {
        var customerId = Guid.NewGuid().ToString();
        var cart = CreateCart(customerId);

        try
        {
            cart.AddItem(
                "PRODUCT-001",
                "VARIANT-001",
                2,
                2499.50m,
                15);

            await _repository.AddAsync(cart);

            var result = await _repository.GetByCustomerIdAsync(customerId);

            Assert.NotNull(result);

            var item = Assert.Single(result.Items);

            Assert.Equal("PRODUCT-001", item.ProductId);
            Assert.Equal("VARIANT-001", item.VariantId);
            Assert.Equal(2, item.Quantity);
            Assert.Equal(2499.50m, item.UnitPriceAtAdd);
            Assert.Equal(15, item.AvailableQuantityAtAdd);
        }
        finally
        {
            await DeleteCartAsync(cart.Id, customerId);
        }
    }

    [Fact]
    public async Task Should_Preserve_Timestamps_And_Multiple_Cart_Items()
    {
        var customerId = Guid.NewGuid().ToString();
        var cart = CreateCart(customerId);

        try
        {
            cart.AddItem(
                "PRODUCT-001",
                "VARIANT-001",
                2,
                1999m,
                10);

            cart.AddItem(
                "PRODUCT-002",
                "VARIANT-002",
                1,
                999m,
                5);

            var expectedCreatedAt = cart.CreatedAtUtc;
            var expectedUpdatedAt = cart.UpdatedAtUtc;

            await _repository.AddAsync(cart);

            var result = await _repository.GetByCustomerIdAsync(customerId);

            Assert.NotNull(result);

            Assert.Equal(expectedCreatedAt, result.CreatedAtUtc);
            Assert.Equal(expectedUpdatedAt, result.UpdatedAtUtc);

            Assert.Equal(2, result.Items.Count);
            Assert.Equal(3, result.TotalQuantity);
            Assert.Equal(4997m, result.TotalAmount);

            Assert.Contains(
                result.Items,
                item => item.ProductId == "PRODUCT-001");

            Assert.Contains(
                result.Items,
                item => item.ProductId == "PRODUCT-002");
        }
        finally
        {
            await DeleteCartAsync(cart.Id, customerId);
        }
    }

    private static Cart CreateCart(string customerId)
    {
        return new Cart(customerId);
    }

    private async Task DeleteCartAsync(
        string cartId,
        string customerId)
    {
        using var response = await _container.DeleteItemStreamAsync(
            cartId,
            new PartitionKey(customerId));
    }

    public void Dispose()
    {
        _cosmosClient.Dispose();
    }
}
