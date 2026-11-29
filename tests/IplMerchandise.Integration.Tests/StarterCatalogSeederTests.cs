using IplMerchandise.Application.Abstractions.Persistence;
using IplMerchandise.Domain.Entities;
using IplMerchandise.Infrastructure.CosmosDb;
using Microsoft.Extensions.Logging.Abstractions;

namespace IplMerchandise.Integration.Tests;

public sealed class StarterCatalogSeederTests
{
    [Fact]
    public async Task SeedAsync_Should_CreateFourFranchisesProductsAndVariantStock_AndBeIdempotent()
    {
        var franchiseRepository = new FakeFranchiseRepository();
        var productRepository = new FakeProductRepository();
        var inventoryRepository = new FakeInventoryRepository();
        var shippingRateRepository = new FakeShippingRateRepository();
        var preexistingRate = new ShippingRate("MH", 125m, "Maharashtra custom rate");
        shippingRateRepository.Items[preexistingRate.StateCode] = preexistingRate;
        var seeder = new StarterCatalogSeeder(
            franchiseRepository,
            productRepository,
            inventoryRepository,
            shippingRateRepository,
            NullLogger<StarterCatalogSeeder>.Instance);

        await seeder.SeedAsync();

        Assert.Equal(4, franchiseRepository.Items.Count);
        Assert.Equal(new[] { "CSK", "KKR", "MI", "RCB" }, franchiseRepository.Items.Keys.Order().ToArray());
        Assert.Equal(16, productRepository.Items.Count);
        Assert.Equal(24, inventoryRepository.Items.Count);
        Assert.Equal(36, shippingRateRepository.Items.Count);
        Assert.Equal(125m, shippingRateRepository.Items["MH"].ShippingCharge);
        Assert.Equal("Maharashtra custom rate", shippingRateRepository.Items["MH"].StateName);
        Assert.All(shippingRateRepository.Items.Values.Where(rate => rate.StateCode != "MH"), rate =>
        {
            Assert.True(rate.IsActive);
            Assert.Equal(99m, rate.ShippingCharge);
            Assert.False(string.IsNullOrWhiteSpace(rate.StateName));
        });
        Assert.All(productRepository.Items.Values, product =>
        {
            Assert.NotNull(product.ImageUrl);
            Assert.StartsWith("https://", product.ImageUrl);
        });
        Assert.All(franchiseRepository.Items.Values, franchise =>
        {
            var products = productRepository.Items.Values
                .Where(product => product.FranchiseId == franchise.Id)
                .ToArray();
            Assert.Equal(4, products.Length);
            Assert.Contains(products, product => product.ProductType == "Jersey");
            Assert.Contains(products, product => product.ProductType == "Cap");
            Assert.Contains(products, product => product.ProductType == "Other" && product.Name.Contains("Scarf", StringComparison.Ordinal));
            var limitedEdition = Assert.Single(products.Where(product => product.Name.Contains("Limited Edition", StringComparison.Ordinal)));
            var limitedVariant = Assert.Single(limitedEdition.Variants, variant => variant.EditionSize == 500);
            var limitedInventory = inventoryRepository.Items.Values.Single(item => item.VariantId == limitedVariant.Id);
            Assert.Equal(500, limitedInventory.EditionSize);
            Assert.Equal(30, limitedInventory.TotalProducedQuantity);
        });
        Assert.All(inventoryRepository.Items.Values, inventory =>
        {
            Assert.Equal(30, inventory.OnHandQuantity);
            Assert.True(Guid.TryParse(inventory.Id, out _));
        });
        Assert.All(franchiseRepository.Items.Values, franchise => Assert.True(Guid.TryParse(franchise.Id, out _)));
        Assert.All(productRepository.Items.Values, product =>
        {
            Assert.True(Guid.TryParse(product.Id, out _));
            Assert.All(product.Variants, variant => Assert.True(Guid.TryParse(variant.Id, out _)));
        });

        var preservedInventory = inventoryRepository.Items.Values.First();
        preservedInventory.AddStock(3);
        var franchiseCount = franchiseRepository.Items.Count;
        var productCount = productRepository.Items.Count;
        var inventoryCount = inventoryRepository.Items.Count;
        var shippingRateCount = shippingRateRepository.Items.Count;
        var seededIds = franchiseRepository.Items.Values.Select(item => item.Id)
            .Concat(productRepository.Items.Values.Select(item => item.Id))
            .Concat(productRepository.Items.Values.SelectMany(item => item.Variants).Select(item => item.Id))
            .Concat(inventoryRepository.Items.Values.Select(item => item.Id))
            .Order()
            .ToArray();

        await seeder.SeedAsync();

        Assert.Equal(franchiseCount, franchiseRepository.Items.Count);
        Assert.Equal(productCount, productRepository.Items.Count);
        Assert.Equal(inventoryCount, inventoryRepository.Items.Count);
        Assert.Equal(shippingRateCount, shippingRateRepository.Items.Count);
        Assert.Equal(125m, shippingRateRepository.Items["MH"].ShippingCharge);
        Assert.Equal(33, preservedInventory.OnHandQuantity);
        Assert.Equal(723, inventoryRepository.Items.Values.Sum(item => item.OnHandQuantity));
        var idsAfterReseeding = franchiseRepository.Items.Values.Select(item => item.Id)
            .Concat(productRepository.Items.Values.Select(item => item.Id))
            .Concat(productRepository.Items.Values.SelectMany(item => item.Variants).Select(item => item.Id))
            .Concat(inventoryRepository.Items.Values.Select(item => item.Id))
            .Order()
            .ToArray();
        Assert.Equal(seededIds, idsAfterReseeding);
    }

    private sealed class FakeShippingRateRepository : IShippingRateRepository
    {
        public Dictionary<string, ShippingRate> Items { get; } = new(StringComparer.OrdinalIgnoreCase);

        public Task AddAsync(ShippingRate rate, CancellationToken cancellationToken = default)
        {
            Items.Add(rate.StateCode, rate);
            return Task.CompletedTask;
        }

        public Task SaveAsync(ShippingRate rate, CancellationToken cancellationToken = default)
        {
            Items[rate.StateCode] = rate;
            return Task.CompletedTask;
        }

        public Task<ShippingRate?> GetByStateCodeAsync(string stateCode, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.GetValueOrDefault(stateCode));

        public Task<IReadOnlyList<ShippingRate>> GetAllAsync(bool activeOnly = false, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<ShippingRate> result = Items.Values
                .Where(rate => !activeOnly || rate.IsActive)
                .ToList();
            return Task.FromResult(result);
        }
    }

    private sealed class FakeFranchiseRepository : IFranchiseRepository
    {
        public Dictionary<string, Franchise> Items { get; } = new(StringComparer.OrdinalIgnoreCase);

        public Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.Values.Any(item => item.Code.Equals(code, StringComparison.OrdinalIgnoreCase)));

        public Task<Franchise?> GetByIdAsync(string franchiseId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.Values.FirstOrDefault(item => item.Id == franchiseId));

        public Task AddAsync(Franchise franchise, CancellationToken cancellationToken = default)
        {
            Items[franchise.Code] = franchise;
            return Task.CompletedTask;
        }

        public Task<bool> UpdateAsync(Franchise franchise, CancellationToken cancellationToken = default)
        {
            var existing = Items.FirstOrDefault(item => item.Value.Id == franchise.Id);
            if (existing.Equals(default(KeyValuePair<string, Franchise>)))
                return Task.FromResult(false);

            Items.Remove(existing.Key);
            Items[franchise.Code] = franchise;
            return Task.FromResult(true);
        }

        public Task<IReadOnlyList<Franchise>> GetAllAsync(bool activeOnly = false, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Franchise> result = Items.Values
                .Where(item => !activeOnly || item.IsActive)
                .ToList();
            return Task.FromResult(result);
        }
    }

    private sealed class FakeProductRepository : IProductRepository
    {
        public Dictionary<(string FranchiseId, string ProductId), Product> Items { get; } = [];

        public Task AddAsync(Product product, CancellationToken cancellationToken = default)
        {
            Items[(product.FranchiseId, product.Id)] = product;
            return Task.CompletedTask;
        }

        public Task<Product?> GetByIdAsync(string franchiseId, string productId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.GetValueOrDefault((franchiseId, productId)));

        public Task<IReadOnlyList<Product>> GetByFranchiseAsync(string? franchiseId, bool activeOnly = false, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<Product> result = Items.Values
                .Where(item => item.FranchiseId == franchiseId && (!activeOnly || item.IsActive))
                .ToList();
            return Task.FromResult(result);
        }
    }

    private sealed class FakeInventoryRepository : IInventoryRepository
    {
        public Dictionary<(string FranchiseId, string ProductId, string VariantId), InventoryItem> Items { get; } = [];

        public Task<InventoryItem?> GetByProductAndVariantAsync(string franchiseId, string productId, string variantId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Items.GetValueOrDefault((franchiseId, productId, variantId)));

        public Task SaveAsync(InventoryItem inventoryItem, CancellationToken cancellationToken = default)
        {
            Items[(inventoryItem.FranchiseId, inventoryItem.ProductId, inventoryItem.VariantId)] = inventoryItem;
            return Task.CompletedTask;
        }

        public Task AddAuditAsync(InventoryAudit audit, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<IReadOnlyList<InventoryItem>> GetByFranchiseAsync(string franchiseId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<InventoryItem> result = Items.Values
                .Where(item => item.FranchiseId == franchiseId)
                .ToList();
            return Task.FromResult(result);
        }
    }
}
