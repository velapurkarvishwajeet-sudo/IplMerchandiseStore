
using System.Net;
using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;
using IplMerchandise.Domain.Enums;
using IplMerchandise.Infrastructure.Repositories;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Configuration;

namespace IplMerchandise.Integration.Tests.Repositories;

public sealed class InventoryRepositoryTests : IDisposable
{
    private const string DatabaseName = "IplMerchandiseStore";

    private readonly CosmosClient _cosmosClient;
    private readonly InventoryRepository _repository;
    private readonly Container _inventoryContainer;
    private readonly Container _inventoryAuditsContainer;

    public InventoryRepositoryTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<InventoryRepositoryTests>()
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

        _repository = new InventoryRepository(
            _cosmosClient,
            DatabaseName);

        var database = _cosmosClient.GetDatabase(DatabaseName);

        _inventoryContainer = database.GetContainer("Inventory");
        _inventoryAuditsContainer = database.GetContainer("InventoryAudits");
    }

    [Fact]
    public async Task Should_Create_And_Retrieve_Inventory_Item()
    {
        var inventory = CreateInventory("MI");

        try
        {
            await _repository.SaveAsync(inventory);

            var result = await _repository.GetByProductAndVariantAsync(
                inventory.FranchiseId,
                inventory.ProductId,
                inventory.VariantId);

            Assert.NotNull(result);
            Assert.Equal(inventory.Id, result.Id);
            Assert.Equal(inventory.FranchiseId, result.FranchiseId);
            Assert.Equal(inventory.ProductId, result.ProductId);
            Assert.Equal(inventory.VariantId, result.VariantId);
            Assert.Equal(100, result.OnHandQuantity);
            Assert.Equal(0, result.ReservedQuantity);
            Assert.Equal(100, result.SellableQuantity);
            Assert.False(string.IsNullOrWhiteSpace(result.ETag));
        }
        finally
        {
            await DeleteInventoryAsync(inventory.Id, inventory.FranchiseId);
        }
    }

    [Fact]
    public async Task Should_Update_Existing_Inventory_Item()
    {
        var inventory = CreateInventory("MI");

        try
        {
            await _repository.SaveAsync(inventory);

            inventory.AddStock(25);

            await _repository.SaveAsync(inventory);

            var result = await _repository.GetByProductAndVariantAsync(
                inventory.FranchiseId,
                inventory.ProductId,
                inventory.VariantId);

            Assert.NotNull(result);
            Assert.Equal(125, result.OnHandQuantity);
            Assert.Equal(125, result.SellableQuantity);
        }
        finally
        {
            await DeleteInventoryAsync(inventory.Id, inventory.FranchiseId);
        }
    }

    [Fact]
    public async Task Should_Reject_Concurrent_Update_With_Stale_Etag()
    {
        var inventory = CreateInventory("MI");

        try
        {
            await _repository.SaveAsync(inventory);
            var firstRead = await _repository.GetByProductAndVariantAsync(inventory.FranchiseId, inventory.ProductId, inventory.VariantId);
            var secondRead = await _repository.GetByProductAndVariantAsync(inventory.FranchiseId, inventory.ProductId, inventory.VariantId);
            Assert.NotNull(firstRead);
            Assert.NotNull(secondRead);

            firstRead.AddStock(1);
            secondRead.AddStock(2);
            await _repository.SaveAsync(firstRead);

            await Assert.ThrowsAsync<StaleWriteException>(() => _repository.SaveAsync(secondRead));

            var saved = await _repository.GetByProductAndVariantAsync(inventory.FranchiseId, inventory.ProductId, inventory.VariantId);
            Assert.NotNull(saved);
            Assert.Equal(101, saved.OnHandQuantity);
        }
        finally
        {
            await DeleteInventoryAsync(inventory.Id, inventory.FranchiseId);
        }
    }

    [Fact]
    public async Task Should_Return_Inventory_Only_For_Requested_Franchise()
    {
        var miInventory = CreateInventory("MI");
        var cskInventory = CreateInventory("CSK");

        try
        {
            await _repository.SaveAsync(miInventory);
            await _repository.SaveAsync(cskInventory);

            var result = await _repository.GetByFranchiseAsync("MI");

            var listedInventory = Assert.Single(result, item => item.Id == miInventory.Id);
            Assert.False(string.IsNullOrWhiteSpace(listedInventory.ETag));
            Assert.DoesNotContain(result, item => item.Id == cskInventory.Id);
        }
        finally
        {
            await DeleteInventoryAsync(
                miInventory.Id,
                miInventory.FranchiseId);

            await DeleteInventoryAsync(
                cskInventory.Id,
                cskInventory.FranchiseId);
        }
    }

    [Fact]
    public async Task Should_Persist_Inventory_Audit()
    {
        var auditId = Guid.NewGuid().ToString();
        const string franchiseId = "MI";

        var audit = new InventoryAudit(
            auditId,
            franchiseId,
            "PRODUCT-001",
            "VARIANT-001",
            0,
            100,
            InventoryChangeReason.InitialStock,
            "admin-001",
            "Initial stock",
            null);

        try
        {
            await _repository.AddAuditAsync(audit);

            using var response =
                await _inventoryAuditsContainer.ReadItemStreamAsync(
                    auditId,
                    new PartitionKey(franchiseId));

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        finally
        {
            await DeleteAuditAsync(auditId, franchiseId);
        }
    }

    private static InventoryItem CreateInventory(string franchiseId)
    {
        var id = Guid.NewGuid().ToString();

        return new InventoryItem(
            id,
            franchiseId,
            $"PRODUCT-{id}",
            $"VARIANT-{id}",
            100);
    }

    private async Task DeleteInventoryAsync(
        string id,
        string franchiseId)
    {
        using var response =
            await _inventoryContainer.DeleteItemStreamAsync(
                id,
                new PartitionKey(franchiseId));
    }

    private async Task DeleteAuditAsync(
        string id,
        string franchiseId)
    {
        using var response =
            await _inventoryAuditsContainer.DeleteItemStreamAsync(
                id,
                new PartitionKey(franchiseId));
    }

    public void Dispose()
    {
        _cosmosClient.Dispose();
    }
}
