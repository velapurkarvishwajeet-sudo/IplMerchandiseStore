using IplMerchandise.Integration.Tests.Models;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;

namespace IplMerchandise.Integration.Tests;

public sealed class CosmosDbConnectivityTests
{
    [Fact]
    public async Task Should_Write_And_Read_Franchise_Document()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<CosmosDbConnectivityTests>()
            .Build();

        var connectionString =
            configuration.GetConnectionString("CosmosDb");

        Assert.False(
            string.IsNullOrWhiteSpace(connectionString),
            "COSMOSDB_CONNECTION_STRING environment variable is missing.");

        using var client = new CosmosClient(
            connectionString,
            new CosmosClientOptions
            {
                ConnectionMode = ConnectionMode.Gateway
            });

        var database = client.GetDatabase("IplMerchandiseStore");
        var container = database.GetContainer("Franchises");

        var id = $"connectivity-test-{Guid.NewGuid():N}";

        var document = new CosmosConnectivityTestDocument
        {
            Id = id,
            FranchiseId = id,
            Name = "Cosmos Connectivity Test",
            CreatedAtUtc = DateTime.UtcNow
        };

        var itemCreated = false;

        try
        {
            await container.CreateItemAsync(
                document,
                new PartitionKey(document.Id));

            itemCreated = true;

            var response =
                await container.ReadItemAsync<CosmosConnectivityTestDocument>(
                    document.Id,
                    new PartitionKey(document.Id));

            Assert.Equal(document.Id, response.Resource.Id);
            Assert.Equal(document.Name, response.Resource.Name);
        }
        finally
        {
            if (itemCreated)
            {
                await container.DeleteItemAsync<CosmosConnectivityTestDocument>(
                    id,
                    new PartitionKey(id));
            }
        }
    }
}
