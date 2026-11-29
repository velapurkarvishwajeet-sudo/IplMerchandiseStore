
using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Application.Features.Inventory.Queries;
using IplMerchandise.Domain.Entities;
using Xunit;

namespace IplMerchandise.Application.Tests.Features.Inventory.Queries.GetInventory;

public sealed class GetInventoryQueryTests
{
    [Fact]
    public async Task Handle_Should_Return_Inventory_For_Franchise()
    {
        var inventory = new[]
        {
            CreateInventory("INVENTORY-001", "MI"),
            CreateInventory("INVENTORY-002", "MI"),
            CreateInventory("INVENTORY-003", "CSK")
        };

        var repository = new FakeInventoryRepository(inventory);
        var handler = new GetInventoryQueryHandler(repository);

        var result = await handler.Handle(new GetInventoryQuery("MI"));

        Assert.Equal(2, result.Count);
        Assert.All(result, item => Assert.Equal("MI", item.FranchiseId));
    }

    [Fact]
    public async Task Handle_Should_Return_Empty_When_Franchise_Has_No_Inventory()
    {
        var repository = new FakeInventoryRepository([]);
        var handler = new GetInventoryQueryHandler(repository);

        var result = await handler.Handle(new GetInventoryQuery("MI"));

        Assert.Empty(result);
    }

    [Fact]
    public async Task Handle_Should_Pass_CancellationToken_To_Repository()
    {
        var repository = new FakeInventoryRepository([]);
        var handler = new GetInventoryQueryHandler(repository);

        using var cancellationSource = new CancellationTokenSource();

        await handler.Handle(
            new GetInventoryQuery("MI"),
            cancellationSource.Token);

        Assert.Equal(
            cancellationSource.Token,
            repository.ReceivedCancellationToken);
    }

    [Fact]
    public async Task Handle_Should_Reject_Null_Query()
    {
        var handler = new GetInventoryQueryHandler(
            new FakeInventoryRepository([]));

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => handler.Handle(null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Handle_Should_Reject_Empty_FranchiseId(string franchiseId)
    {
        var handler = new GetInventoryQueryHandler(
            new FakeInventoryRepository([]));

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.Handle(new GetInventoryQuery(franchiseId)));
    }

    private static InventoryItem CreateInventory(
        string id,
        string franchiseId)
    {
        return new InventoryItem(
            id,
            franchiseId,
            "PRODUCT-001",
            "VARIANT-001",
            100);
    }

    private sealed class FakeInventoryRepository : IInventoryRepository
    {
        private readonly IReadOnlyList<InventoryItem> _inventory;

        public CancellationToken ReceivedCancellationToken { get; private set; }

        public FakeInventoryRepository(
            IReadOnlyList<InventoryItem> inventory)
        {
            _inventory = inventory;
        }

        public Task<InventoryItem?> GetByProductAndVariantAsync(
            string franchiseId,
            string productId,
            string variantId,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task SaveAsync(
            InventoryItem inventoryItem,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task AddAuditAsync(
            InventoryAudit audit,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyList<InventoryItem>> GetByFranchiseAsync(
            string franchiseId,
            CancellationToken cancellationToken = default)
        {
            ReceivedCancellationToken = cancellationToken;

            IReadOnlyList<InventoryItem> result = [.. _inventory.Where(item => item.FranchiseId == franchiseId)];

            return Task.FromResult(result);
        }
    }
}
