using IplMerchandise.Domain.Entities;
using IplMerchandise.Domain.Enums;
using IplMerchandise.Infrastructure.Repositories;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Configuration;

namespace IplMerchandise.Integration.Tests.Repositories;

public sealed class PriceAuditRepositoryTests : IDisposable
{
    private const string DatabaseName = "IplMerchandiseStore";
    private readonly CosmosClient _client;

    public PriceAuditRepositoryTests()
    {
        var configuration = new ConfigurationBuilder().AddUserSecrets<PriceAuditRepositoryTests>().Build();
        var connectionString = configuration.GetConnectionString("CosmosDb")
            ?? throw new InvalidOperationException("Cosmos DB connection string is not configured in User Secrets.");
        _client = new CosmosClient(connectionString, new CosmosClientOptions { ConnectionMode = ConnectionMode.Gateway });
    }

    [Fact]
    public async Task Should_AddPriceAuditRecord()
    {
        var audit = new PriceAudit("MI", "PRODUCT-" + Guid.NewGuid().ToString("N"), 999m, 1099m, PriceChangeReason.AdministrativeUpdate, "VARIANT-TEST", "ADMIN-TEST");
        var repository = new PriceAuditRepository(_client, DatabaseName);

        try
        {
            await repository.AddAsync(audit);

            var container = _client.GetDatabase(DatabaseName).GetContainer("PriceAudits");
            var response = await container.ReadItemAsync<dynamic>(audit.Id, new PartitionKey(audit.FranchiseId));
            Assert.NotNull(response.Resource);
        }
        finally
        {
            try
            {
                await _client.GetDatabase(DatabaseName).GetContainer("PriceAudits")
                    .DeleteItemAsync<object>(audit.Id, new PartitionKey(audit.FranchiseId));
            }
            catch (CosmosException exception)
                when (exception.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
            }
        }
    }

    public void Dispose() => _client.Dispose();
}
