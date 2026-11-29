using IplMerchandise.Domain.Entities;
using IplMerchandise.Domain.Enums;
using IplMerchandise.Infrastructure.Repositories;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Configuration;

namespace IplMerchandise.Integration.Tests.Repositories;

public sealed class OrderRepositoryTests : IDisposable
{
    private const string DatabaseName = "IplMerchandiseStore";
    private readonly CosmosClient _client;

    public OrderRepositoryTests()
    {
        var configuration = new ConfigurationBuilder().AddUserSecrets<OrderRepositoryTests>().Build();
        var connectionString = configuration.GetConnectionString("CosmosDb")
            ?? throw new InvalidOperationException("Cosmos DB connection string is not configured in User Secrets.");
        _client = new CosmosClient(connectionString, new CosmosClientOptions { ConnectionMode = ConnectionMode.Gateway });
    }

    [Fact]
    public async Task Should_Create_Read_Update_WithStatusHistory()
    {
        var customerId = Guid.NewGuid().ToString();
        var address = new OrderShippingAddress("Test Customer", "9876543210", "1 Stadium Road", null, "Mumbai", "MH", "400001");
        var item = new OrderItem("MI", "PRODUCT-TEST", "Test Jersey", "VARIANT-TEST", "SKU-TEST", "M", 1, 999m);
        var order = new Order(customerId, "IPL-TEST-001", [item], address, 49m);
        var repository = new OrderRepository(_client, DatabaseName);

        try
        {
            await repository.AddAsync(order, order.StatusHistory);

            var restored = await repository.GetByIdAsync(customerId, order.Id);
            Assert.NotNull(restored);
            Assert.Equal(OrderStatus.Pending, restored.Status);
            Assert.NotEmpty(restored.StatusHistory);

            restored.Confirm();
            await repository.SaveAsync(restored, restored.StatusHistory);

            var confirmed = await repository.GetByIdAsync(customerId, order.Id);
            Assert.Equal(OrderStatus.Confirmed, confirmed!.Status);
        }
        finally
        {
            try
            {
                await _client.GetDatabase(DatabaseName).GetContainer("Orders")
                    .DeleteItemAsync<object>(order.Id, new PartitionKey(customerId));
            }
            catch (CosmosException exception)
                when (exception.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
            }
        }
    }

    public void Dispose() => _client.Dispose();
}
