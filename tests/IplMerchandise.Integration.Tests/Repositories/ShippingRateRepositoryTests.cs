using IplMerchandise.Domain.Entities;
using IplMerchandise.Infrastructure.Repositories;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Configuration;

namespace IplMerchandise.Integration.Tests.Repositories;

public sealed class ShippingRateRepositoryTests : IDisposable
{
    private const string DatabaseName = "IplMerchandiseStore";
    private readonly CosmosClient _client;

    public ShippingRateRepositoryTests()
    {
        var configuration = new ConfigurationBuilder().AddUserSecrets<ShippingRateRepositoryTests>().Build();
        var connectionString = configuration.GetConnectionString("CosmosDb")
            ?? throw new InvalidOperationException("Cosmos DB connection string is not configured in User Secrets.");
        _client = new CosmosClient(connectionString, new CosmosClientOptions { ConnectionMode = ConnectionMode.Gateway });
    }

    [Fact]
    public async Task Should_Create_Read_Update_And_Deactivate()
    {
        const string code = "AP";
        var repository = new ShippingRateRepository(_client, DatabaseName);

        try
        {
            await DeleteIfPresentAsync(code);
            var rate = new ShippingRate(code, 49m, "Andhra Pradesh");
            await repository.AddAsync(rate);

            var restored = await repository.GetByStateCodeAsync(code);
            Assert.NotNull(restored);
            Assert.Equal(49m, restored.ShippingCharge);

            restored.Update(79m, "Andhra Pradesh Updated");
            await repository.SaveAsync(restored);

            var updated = await repository.GetByStateCodeAsync(code);
            Assert.NotNull(updated);
            Assert.Equal(79m, updated.ShippingCharge);

            updated.Deactivate();
            await repository.SaveAsync(updated);
            Assert.False((await repository.GetByStateCodeAsync(code))!.IsActive);
        }
        finally
        {
            await DeleteIfPresentAsync(code);
        }
    }

    private async Task DeleteIfPresentAsync(string code)
    {
        try
        {
            await _client.GetDatabase(DatabaseName).GetContainer("ShippingRates")
                .DeleteItemAsync<object>(code, new PartitionKey(code));
        }
        catch (CosmosException exception)
            when (exception.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
        }
    }

    public void Dispose() => _client.Dispose();
}
