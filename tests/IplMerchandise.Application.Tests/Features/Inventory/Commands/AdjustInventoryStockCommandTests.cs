
using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Application.Features.Inventory.Commands;
using IplMerchandise.Domain.Entities;
using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Application.Tests.Features.Inventory.Commands.AdjustInventoryStock;

public sealed class AdjustInventoryStockCommandTests
{
    [Fact]
    public async Task Handle_Should_Reject_Adjustment_When_InventoryDoesNotExist()
    {
        var repository = new FakeInventoryRepository();
        var handler = CreateHandler(repository);

        await Assert.ThrowsAsync<StaleWriteException>(() => handler.Handle(CreateCommand(
            onHandQuantity: 150,
            changeReason: InventoryChangeReason.InitialStock)));

        Assert.Empty(repository.InventoryItems);
        Assert.Empty(repository.Audits);
    }

    [Fact]
    public async Task Handle_Should_Set_OnHandQuantity_For_Existing_Inventory()
    {
        var repository = new FakeInventoryRepository();
        repository.AddExistingInventory(CreateInventory(100));

        var handler = CreateHandler(repository);

        await handler.Handle(CreateCommand(onHandQuantity: 150));

        var inventory = Assert.Single(repository.InventoryItems);
        var audit = Assert.Single(repository.Audits);

        Assert.Equal(150, inventory.OnHandQuantity);
        Assert.Equal(100, audit.PreviousQuantity);
        Assert.Equal(150, audit.NewQuantity);
    }

    [Fact]
    public async Task Handle_Should_Replace_OnHandQuantity_When_Reducing_Stock()
    {
        var repository = new FakeInventoryRepository();
        repository.AddExistingInventory(CreateInventory(100));

        var handler = CreateHandler(repository);

        await handler.Handle(CreateCommand(
            onHandQuantity: 80,
            changeReason: InventoryChangeReason.DamagedStock));

        var inventory = Assert.Single(repository.InventoryItems);
        var audit = Assert.Single(repository.Audits);

        Assert.Equal(80, inventory.OnHandQuantity);
        Assert.Equal(100, audit.PreviousQuantity);
        Assert.Equal(80, audit.NewQuantity);
        Assert.Equal(InventoryChangeReason.DamagedStock, audit.ChangeReason);
    }

    [Fact]
    public async Task Handle_Should_Preserve_Reserved_Quantity_When_Replacing_OnHand()
    {
        var repository = new FakeInventoryRepository();
        repository.AddExistingInventory(CreateInventory(
            onHandQuantity: 100,
            reservedQuantity: 20));

        var handler = CreateHandler(repository);

        await handler.Handle(CreateCommand(onHandQuantity: 130));

        var inventory = Assert.Single(repository.InventoryItems);

        Assert.Equal(130, inventory.OnHandQuantity);
        Assert.Equal(20, inventory.ReservedQuantity);
        Assert.Equal(110, inventory.SellableQuantity);
    }

    [Fact]
    public async Task Handle_Should_RejectProductionBeyondLimitedEditionSize()
    {
        var repository = new FakeInventoryRepository();
        var inventory = new InventoryItem(
            "INVENTORY-001", "MI", "PRODUCT-001", "VARIANT-001", 4,
            editionSize: null, totalProducedQuantity: 9, etag: "etag-1");
        repository.AddExistingInventory(inventory);
        var handler = CreateHandler(repository, editionSize: 10);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.Handle(CreateCommand(onHandQuantity: 6)));

        Assert.Equal(4, inventory.OnHandQuantity);
        Assert.Equal(9, inventory.TotalProducedQuantity);
        Assert.Empty(repository.Audits);
    }

    [Fact]
    public async Task Handle_Should_Reject_Removal_Exceeding_Sellable_Stock()
    {
        var repository = new FakeInventoryRepository();
        repository.AddExistingInventory(CreateInventory(
            onHandQuantity: 100,
            reservedQuantity: 20));

        var handler = CreateHandler(repository);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.Handle(CreateCommand(onHandQuantity: 10)));

        Assert.Equal(100, repository.InventoryItems.Single().OnHandQuantity);
        Assert.Empty(repository.Audits);
    }

    [Fact]
    public async Task Handle_Should_Reject_Stale_Etag_BeforeChangingInventory()
    {
        var repository = new FakeInventoryRepository();
        var inventory = CreateInventory(100);
        repository.AddExistingInventory(inventory);
        var handler = CreateHandler(repository);

        await Assert.ThrowsAsync<StaleWriteException>(
            () => handler.Handle(CreateCommand(onHandQuantity: 110, expectedETag: "stale-etag")));

        Assert.Equal(100, inventory.OnHandQuantity);
        Assert.Empty(repository.Audits);
    }

    [Fact]
    public async Task Handle_Should_Set_OnHandQuantity_To_Zero_When_Unreserved()
    {
        var repository = new FakeInventoryRepository();
        repository.AddExistingInventory(CreateInventory(100));
        var handler = CreateHandler(repository);

        await handler.Handle(CreateCommand(onHandQuantity: 0));

        Assert.Equal(0, repository.InventoryItems.Single().OnHandQuantity);
        Assert.Equal(0, repository.Audits.Single().NewQuantity);
    }

    [Fact]
    public async Task Handle_Should_Reject_Negative_OnHandQuantity()
    {
        var handler = CreateHandler();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => handler.Handle(CreateCommand(onHandQuantity: -1)));
    }

    [Fact]
    public async Task Handle_Should_NotChangeInventoryOrCreateAudit_WhenTargetIsUnchanged()
    {
        var repository = new FakeInventoryRepository();
        repository.AddExistingInventory(CreateInventory(100));
        var handler = CreateHandler(repository);

        await handler.Handle(CreateCommand(onHandQuantity: 100));

        Assert.Equal(100, repository.InventoryItems.Single().OnHandQuantity);
        Assert.Empty(repository.Audits);
    }

    [Fact]
    public async Task Handle_Should_Reject_Null_Command()
    {
        var handler = CreateHandler();

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => handler.Handle(null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Handle_Should_Reject_Empty_FranchiseId(string franchiseId)
    {
        var handler = CreateHandler();

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.Handle(CreateCommand(franchiseId: franchiseId)));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Handle_Should_Reject_Empty_ProductId(string productId)
    {
        var handler = CreateHandler();

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.Handle(CreateCommand(productId: productId)));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Handle_Should_Reject_Empty_VariantId(string variantId)
    {
        var handler = CreateHandler();

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.Handle(CreateCommand(variantId: variantId)));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Handle_Should_Reject_Empty_ChangedBy(string changedBy)
    {
        var handler = CreateHandler();

        await Assert.ThrowsAsync<ArgumentException>(
            () => handler.Handle(CreateCommand(changedBy: changedBy)));
    }

    [Fact]
    public async Task Handle_Should_Pass_CancellationToken_To_Repository()
    {
        var repository = new FakeInventoryRepository();
        repository.AddExistingInventory(CreateInventory(10));
        var handler = CreateHandler(repository);

        using var cancellationSource = new CancellationTokenSource();

        await handler.Handle(
            CreateCommand(),
            cancellationSource.Token);

        Assert.Equal(
            cancellationSource.Token,
            repository.ReceivedCancellationToken);
    }

    private static AdjustInventoryStockCommandHandler CreateHandler(
        FakeInventoryRepository? inventoryRepository = null,
        int? editionSize = null)
    {
        return new AdjustInventoryStockCommandHandler(
            inventoryRepository ?? new FakeInventoryRepository(),
            new FakeFranchiseRepository(),
            new FakeProductRepository(editionSize));
    }

    private static AdjustInventoryStockCommand CreateCommand(
        string franchiseId = "MI",
        string productId = "PRODUCT-001",
        string variantId = "VARIANT-001",
        int onHandQuantity = 150,
        InventoryChangeReason changeReason = InventoryChangeReason.ManualAdjustment,
        string changedBy = "admin-001",
        string expectedETag = "etag-1")
    {
        return new AdjustInventoryStockCommand(
            franchiseId,
            productId,
            variantId,
            onHandQuantity,
            changeReason,
            changedBy,
            expectedETag,
            "Inventory adjustment test");
    }

    private static InventoryItem CreateInventory(
        int onHandQuantity,
        int reservedQuantity = 0)
    {
        return new InventoryItem(
            "INVENTORY-001",
            "MI",
            "PRODUCT-001",
            "VARIANT-001",
            onHandQuantity,
            reservedQuantity,
            etag: "etag-1");
    }

    private sealed class FakeFranchiseRepository : IFranchiseRepository
    {
        public Task<bool> ExistsByCodeAsync(
            string code,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<Franchise?> GetByIdAsync(
            string franchiseId,
            CancellationToken cancellationToken = default)
        {
            Franchise? franchise = franchiseId == "MI"
                ? new Franchise("MI", "Mumbai Indians", "MI", null, null, true)
                : null;

            return Task.FromResult(franchise);
        }

        public Task AddAsync(
            Franchise franchise,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<bool> UpdateAsync(
            Franchise franchise,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyList<Franchise>> GetAllAsync(
            bool activeOnly = false,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }
    }

    private sealed class FakeProductRepository(int? editionSize) : IProductRepository
    {
        public Task AddAsync(
            Product product,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }

        public Task<Product?> GetByIdAsync(
            string franchiseId,
            string productId,
            CancellationToken cancellationToken = default)
        {
            Product? product = franchiseId == "MI" && productId == "PRODUCT-001"
                ? new Product(
                    "PRODUCT-001",
                    "MI",
                    "Mumbai Indians Jersey",
                    null,
                    "Jersey",
                    [new ProductVariant("VARIANT-001", "MI-JERSEY-M", editionSize: editionSize)],
                    999m)
                : null;

            return Task.FromResult(product);
        }

        public Task<IReadOnlyList<Product>> GetByFranchiseAsync(
            string? franchiseId,
            bool activeOnly = false,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException();
        }
    }

    private sealed class FakeInventoryRepository : IInventoryRepository
    {
        public List<InventoryItem> InventoryItems { get; } = [];

        public List<InventoryAudit> Audits { get; } = [];

        public CancellationToken ReceivedCancellationToken { get; private set; }

        public void AddExistingInventory(InventoryItem inventoryItem)
        {
            InventoryItems.Add(inventoryItem);
        }

        public Task<InventoryItem?> GetByProductAndVariantAsync(
            string franchiseId,
            string productId,
            string variantId,
            CancellationToken cancellationToken = default)
        {
            ReceivedCancellationToken = cancellationToken;

            var inventory = InventoryItems.FirstOrDefault(item =>
                item.FranchiseId == franchiseId &&
                item.ProductId == productId &&
                item.VariantId == variantId);

            return Task.FromResult(inventory);
        }

        public Task SaveAsync(
            InventoryItem inventoryItem,
            CancellationToken cancellationToken = default)
        {
            ReceivedCancellationToken = cancellationToken;

            var existing = InventoryItems.FirstOrDefault(
                item => item.Id == inventoryItem.Id);

            if (existing is not null)
            {
                InventoryItems.Remove(existing);
            }

            InventoryItems.Add(inventoryItem);

            return Task.CompletedTask;
        }

        public Task AddAuditAsync(
            InventoryAudit audit,
            CancellationToken cancellationToken = default)
        {
            ReceivedCancellationToken = cancellationToken;
            Audits.Add(audit);

            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<InventoryItem>> GetByFranchiseAsync(
            string franchiseId,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<InventoryItem> result = [.. InventoryItems.Where(item => item.FranchiseId == franchiseId)];

            return Task.FromResult(result);
        }
    }
}
