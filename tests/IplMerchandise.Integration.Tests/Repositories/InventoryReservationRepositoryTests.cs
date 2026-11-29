using IplMerchandise.Domain.Entities;
using IplMerchandise.Domain.Enums;
using IplMerchandise.Infrastructure.Repositories;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Configuration;

namespace IplMerchandise.Integration.Tests.Repositories;

public sealed class InventoryReservationRepositoryTests : IDisposable
{
    private const string DatabaseName = "IplMerchandiseStore";
    private readonly CosmosClient _client;

    public InventoryReservationRepositoryTests()
    {
        var configuration = new ConfigurationBuilder().AddUserSecrets<InventoryReservationRepositoryTests>().Build();
        var connectionString = configuration.GetConnectionString("CosmosDb")
            ?? throw new InvalidOperationException("Cosmos DB connection string is not configured in User Secrets.");
        _client = new CosmosClient(connectionString, new CosmosClientOptions { ConnectionMode = ConnectionMode.Gateway });
    }

    [Fact]
    public async Task Should_ReserveAndRetrieveReservationByOrder()
    {
        var franchiseId = "MI-" + Guid.NewGuid().ToString("N");
        var productId = "PRODUCT-" + Guid.NewGuid().ToString("N");
        var variantId = "VARIANT-" + Guid.NewGuid().ToString("N");
        var orderId = "ORDER-" + Guid.NewGuid().ToString("N");
        var inventory = new InventoryItem(Guid.NewGuid().ToString(), franchiseId, productId, variantId, 20);
        var inventoryRepository = new InventoryRepository(_client, DatabaseName);
        var reservationRepository = new InventoryReservationRepository(_client, DatabaseName);
        string? reservationId = null;

        try
        {
            await inventoryRepository.SaveAsync(inventory);

            var reservation = await reservationRepository.ReserveAsync(franchiseId, productId, orderId, variantId, 3);
            Assert.NotNull(reservation);
            reservationId = reservation.Id;
            Assert.Equal(InventoryReservationStatus.Reserved, reservation.Status);

            var reservations = await reservationRepository.GetByOrderIdAsync(orderId);
            Assert.Single(reservations);
            Assert.Equal(reservation.Id, reservations[0].Id);
        }
        finally
        {
            var container = _client.GetDatabase(DatabaseName).GetContainer("Inventory");
            if (reservationId is not null)
            {
                try { await container.DeleteItemAsync<object>(reservationId, new PartitionKey(franchiseId)); }
                catch (CosmosException exception) when (exception.StatusCode == System.Net.HttpStatusCode.NotFound) { }
                var auditContainer = _client.GetDatabase(DatabaseName).GetContainer("InventoryAudits");
                await DeleteIfPresent(auditContainer, $"{reservationId}-reserve", franchiseId);
            }
            try { await container.DeleteItemAsync<object>(inventory.Id, new PartitionKey(franchiseId)); }
            catch (CosmosException exception) when (exception.StatusCode == System.Net.HttpStatusCode.NotFound) { }
        }
    }

    [Fact]
    public async Task ConcurrentReservationsForOneUnit_ShouldOnlyReserveOnce()
    {
        var franchiseId = "MI-" + Guid.NewGuid().ToString("N");
        var productId = "PRODUCT-" + Guid.NewGuid().ToString("N");
        var variantId = "VARIANT-" + Guid.NewGuid().ToString("N");
        var orderIds = new[] { "ORDER-" + Guid.NewGuid().ToString("N"), "ORDER-" + Guid.NewGuid().ToString("N") };
        var inventory = new InventoryItem(Guid.NewGuid().ToString(), franchiseId, productId, variantId, 1);
        var inventoryRepository = new InventoryRepository(_client, DatabaseName);
        var reservationRepository = new InventoryReservationRepository(_client, DatabaseName);
        var inventoryContainer = _client.GetDatabase(DatabaseName).GetContainer("Inventory");
        var auditContainer = _client.GetDatabase(DatabaseName).GetContainer("InventoryAudits");

        try
        {
            await inventoryRepository.SaveAsync(inventory);
            var results = await Task.WhenAll(orderIds.Select(orderId => reservationRepository.ReserveAsync(
                franchiseId, productId, orderId, variantId, 1)));
            _ = Assert.Single(results, item => item is not null);

            var savedInventory = await inventoryRepository.GetByProductAndVariantAsync(franchiseId, productId, variantId);
            Assert.NotNull(savedInventory);
            Assert.Equal(0, savedInventory.SellableQuantity);
            Assert.Equal(1, savedInventory.ReservedQuantity);
        }
        finally
        {
            foreach (var orderId in orderIds)
            {
                foreach (var item in await reservationRepository.GetByOrderIdAsync(orderId))
                {
                    await DeleteIfPresent(inventoryContainer, item.Id, franchiseId);
                    await DeleteIfPresent(auditContainer, $"{item.Id}-reserve", franchiseId);
                }
            }
            await DeleteIfPresent(inventoryContainer, inventory.Id, franchiseId);
        }
    }

    [Fact]
    public async Task CommittedReservationRestock_ShouldRestorePhysicalStockOnlyOnce()
    {
        var franchiseId = "MI-" + Guid.NewGuid().ToString("N");
        var productId = "PRODUCT-" + Guid.NewGuid().ToString("N");
        var variantId = "VARIANT-" + Guid.NewGuid().ToString("N");
        var orderId = "ORDER-" + Guid.NewGuid().ToString("N");
        var inventory = new InventoryItem(Guid.NewGuid().ToString(), franchiseId, productId, variantId, 1);
        var inventoryRepository = new InventoryRepository(_client, DatabaseName);
        var reservationRepository = new InventoryReservationRepository(_client, DatabaseName);
        var inventoryContainer = _client.GetDatabase(DatabaseName).GetContainer("Inventory");
        var auditContainer = _client.GetDatabase(DatabaseName).GetContainer("InventoryAudits");
        InventoryReservation? reservation = null;

        try
        {
            await inventoryRepository.SaveAsync(inventory);
            reservation = await reservationRepository.ReserveAsync(franchiseId, productId, orderId, variantId, 1);
            Assert.NotNull(reservation);
            await reservationRepository.CommitAsync(reservation);
            await reservationRepository.RestoreCommittedAsync(reservation);
            await reservationRepository.RestoreCommittedAsync(reservation);

            var restored = await inventoryRepository.GetByProductAndVariantAsync(franchiseId, productId, variantId);
            Assert.NotNull(restored);
            Assert.Equal(1, restored.OnHandQuantity);
            Assert.Equal(0, restored.ReservedQuantity);
            Assert.Equal(InventoryReservationStatus.Restocked,
                (await reservationRepository.GetByIdAsync(franchiseId, reservation.Id))!.Status);
            var cancellationAudit = await auditContainer.ReadItemAsync<Dictionary<string, object>>(
                $"{reservation.Id}-order-cancellation",
                new PartitionKey(franchiseId));
            Assert.Equal(0, Convert.ToInt32(cancellationAudit.Resource["previousQuantity"]));
            Assert.Equal(1, Convert.ToInt32(cancellationAudit.Resource["newQuantity"]));
            Assert.Equal((int)InventoryChangeReason.OrderCancellation,
                Convert.ToInt32(cancellationAudit.Resource["changeReason"]));
        }
        finally
        {
            if (reservation is not null)
            {
                await DeleteIfPresent(inventoryContainer, reservation.Id, franchiseId);
                await DeleteIfPresent(auditContainer, $"{reservation.Id}-reserve", franchiseId);
                await DeleteIfPresent(auditContainer, $"{reservation.Id}-commit", franchiseId);
                await DeleteIfPresent(auditContainer, $"{reservation.Id}-restock", franchiseId);
                await DeleteIfPresent(auditContainer, $"{reservation.Id}-order-cancellation", franchiseId);
            }
            await DeleteIfPresent(inventoryContainer, inventory.Id, franchiseId);
        }
    }

    private static async Task DeleteIfPresent(Container container, string id, string partitionKey)
    {
        try { await container.DeleteItemAsync<object>(id, new PartitionKey(partitionKey)); }
        catch (CosmosException exception) when (exception.StatusCode == System.Net.HttpStatusCode.NotFound) { }
    }

    public void Dispose() => _client.Dispose();
}
