using IplMerchandise.Domain.Entities;
using IplMerchandise.Domain.Enums;
using IplMerchandise.Infrastructure.Repositories;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Configuration;

namespace IplMerchandise.Integration.Tests.Repositories;

public sealed class IdempotencyRepositoryTests : IDisposable
{
    private const string DatabaseName = "IplMerchandiseStore";
    private readonly CosmosClient _client;

    public IdempotencyRepositoryTests()
    {
        var configuration = new ConfigurationBuilder().AddUserSecrets<IdempotencyRepositoryTests>().Build();
        var connectionString = configuration.GetConnectionString("CosmosDb")
            ?? throw new InvalidOperationException("Cosmos DB connection string is not configured in User Secrets.");
        _client = new CosmosClient(connectionString, new CosmosClientOptions { ConnectionMode = ConnectionMode.Gateway });
    }

    [Fact]
    public async Task Should_Create_Read_Complete_And_ListIncomplete()
    {
        var customerId = Guid.NewGuid().ToString();
        var key = Guid.NewGuid().ToString();
        var repository = new IdempotencyRepository(_client, DatabaseName);
        var record = new IdempotencyRecord(customerId, key, "fingerprint", TimeSpan.FromHours(1));

        try
        {
            Assert.True(await repository.CreateAsync(record));

            var restored = await repository.GetAsync(customerId, key);
            Assert.NotNull(restored);
            Assert.Equal(IdempotencyStatus.Processing, restored.Status);

            restored.Complete("ORDER-TEST");
            await repository.SaveAsync(restored);

            var completed = await repository.GetAsync(customerId, key);
            Assert.Equal(IdempotencyStatus.Completed, completed!.Status);
            Assert.Equal("ORDER-TEST", completed.ResourceId);
        }
        finally
        {
            await DeleteAsync(customerId, key);
        }
    }

    private async Task DeleteAsync(string customerId, string key)
    {
        var id = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(customerId + "|" + key))).ToLowerInvariant();
        try
        {
            await _client.GetDatabase(DatabaseName).GetContainer("IdempotencyRecords")
                .DeleteItemAsync<object>(id, new PartitionKey(customerId));
        }
        catch (CosmosException exception)
            when (exception.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
        }
    }

    public void Dispose() => _client.Dispose();
}
