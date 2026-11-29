using IplMerchandise.Domain.Entities;
using IplMerchandise.Infrastructure.Repositories;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Configuration;

namespace IplMerchandise.Integration.Tests.Repositories;

public sealed class FranchiseRepositoryTests
{
    [Fact]
    public async Task Should_Create_Franchise_And_Check_Existing_Code()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<FranchiseRepositoryTests>()
            .Build();

        var connectionString =
            configuration.GetConnectionString("CosmosDb");

        Assert.False(
            string.IsNullOrWhiteSpace(connectionString),
            "Cosmos DB connection string is not configured in User Secrets.");

        const string databaseName = "IplMerchandiseStore";

        using var cosmosClient = new CosmosClient(
            connectionString!,
            new CosmosClientOptions
            {
                ConnectionMode = ConnectionMode.Gateway
            });

        var repository = new FranchiseRepository(
            cosmosClient,
            databaseName);

        var franchiseId = Guid.NewGuid().ToString();

        var franchiseCode =
            $"TEST-{Guid.NewGuid():N}"[..13].ToUpperInvariant();

        var franchise = new Franchise(
            franchiseId,
            "Test Franchise",
            franchiseCode,
            "Integration test franchise",
            null,
            true);

        var container = cosmosClient.GetContainer(
            databaseName,
            "Franchises");

        var documentCreated = false;

        try
        {
            // Act & Assert: Franchise should not exist initially.
            var existsBeforeCreation =
                await repository.ExistsByCodeAsync(franchiseCode);

            Assert.False(existsBeforeCreation);

            // Create franchise.
            await repository.AddAsync(franchise);
            documentCreated = true;

            // Assert: Franchise should now exist.
            var existsAfterCreation =
                await repository.ExistsByCodeAsync(franchiseCode);

            Assert.True(existsAfterCreation);
        }
        finally
        {
            // Clean up the test document.
            if (documentCreated)
            {
                await container.DeleteItemAsync<object>(
                    franchiseId,
                    new PartitionKey(franchiseId));
            }
        }
    }


    [Fact]
    public async Task Should_Return_All_Franchises()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<FranchiseRepositoryTests>()
            .Build();

        var connectionString =
            configuration.GetConnectionString("CosmosDb");

        Assert.False(string.IsNullOrWhiteSpace(connectionString));

        using var cosmosClient = new CosmosClient(
            connectionString!,
            new CosmosClientOptions
            {
                ConnectionMode = ConnectionMode.Gateway
            });

        var repository = new FranchiseRepository(
            cosmosClient,
            "IplMerchandiseStore");

        var franchise = new Franchise(
            Guid.NewGuid().ToString(),
            "Integration Test Franchise",
            $"IT-{Guid.NewGuid():N}"[..11].ToUpperInvariant(),
            null,
            null,
            true);

        var container = cosmosClient.GetContainer(
            "IplMerchandiseStore",
            "Franchises");

        var documentCreated = false;

        try
        {
            // Act
            await repository.AddAsync(franchise);
            documentCreated = true;

            var result = await repository.GetAllAsync();

            // Assert
            Assert.Contains(
                result,
                item => item.Id == franchise.Id);
        }
        finally
        {
            if (documentCreated)
            {
                await container.DeleteItemAsync<object>(
                    franchise.Id,
                    new PartitionKey(franchise.Id));
            }
        }
    }

    [Fact]
    public async Task Should_Return_Only_Active_Franchises()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<FranchiseRepositoryTests>()
            .Build();

        var connectionString =
            configuration.GetConnectionString("CosmosDb");

        Assert.False(string.IsNullOrWhiteSpace(connectionString));

        using var cosmosClient = new CosmosClient(
            connectionString!,
            new CosmosClientOptions
            {
                ConnectionMode = ConnectionMode.Gateway
            });

        var repository = new FranchiseRepository(
            cosmosClient,
            "IplMerchandiseStore");

        var activeFranchise = new Franchise(
            Guid.NewGuid().ToString(),
            "Active Integration Franchise",
            $"IA-{Guid.NewGuid():N}"[..11].ToUpperInvariant(),
            null,
            null,
            true);

        var inactiveFranchise = new Franchise(
            Guid.NewGuid().ToString(),
            "Inactive Integration Franchise",
            $"II-{Guid.NewGuid():N}"[..11].ToUpperInvariant(),
            null,
            null,
            false);

        var container = cosmosClient.GetContainer(
            "IplMerchandiseStore",
            "Franchises");

        var createdIds = new List<string>();

        try
        {
            // Act
            await repository.AddAsync(activeFranchise);
            createdIds.Add(activeFranchise.Id);

            await repository.AddAsync(inactiveFranchise);
            createdIds.Add(inactiveFranchise.Id);

            var result = await repository.GetAllAsync(activeOnly: true);

            // Assert
            Assert.Contains(result, item => item.Id == activeFranchise.Id);
            Assert.DoesNotContain(result, item => item.Id == inactiveFranchise.Id);
        }
        finally
        {
            foreach (var id in createdIds)
            {
                await container.DeleteItemAsync<object>(
                    id,
                    new PartitionKey(id));
            }
        }
    }

}
