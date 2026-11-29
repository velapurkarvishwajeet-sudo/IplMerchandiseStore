
using System.Text;
using System.Text.Json;
using IplMerchandise.Domain.Entities;
using IplMerchandise.Infrastructure.Repositories;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace IplMerchandise.Integration.Tests.Repositories;

public sealed class ProductRepositoryTests
{
    private const string DatabaseName = "IplMerchandiseStore";
    private const string ContainerName = "Products";

    private readonly CosmosClient _cosmosClient;
    private readonly ProductRepository _repository;
    private readonly Container _container;

    public ProductRepositoryTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<ProductRepositoryTests>()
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

        _repository = new ProductRepository(
            _cosmosClient,
            DatabaseName);

        _container = _cosmosClient
            .GetDatabase(DatabaseName)
            .GetContainer(ContainerName);
    }

    [Fact]
    public async Task Should_Create_Product_And_Retrieve_It_By_Franchise()
    {
        var product = CreateProduct(
            franchiseId: "MI",
            name: "Mumbai Indians Jersey");

        try
        {
            await _repository.AddAsync(product);

            var result = await _repository.GetByFranchiseAsync("MI");

            var savedProduct = Assert.Single(result, item => item.Id == product.Id);

            Assert.Equal(product.Name, savedProduct.Name);
            Assert.Equal(product.FranchiseId, savedProduct.FranchiseId);
            Assert.Equal(product.Price, savedProduct.Price);
            Assert.Single(savedProduct.Variants);
            Assert.Equal(
                $"MI-{product.Id[..8]}-JERSEY-M",
                savedProduct.Variants.First().SKU);
        }
        finally
        {
            await DeleteProductAsync(product.Id, product.FranchiseId);
        }
    }

    [Fact]
    public async Task GetPageAsync_Should_Return_Legacy_Product_Documents_Without_DocumentType()
    {
        var franchiseId = "MI";
        var productId = Guid.NewGuid().ToString();
        var variantId = Guid.NewGuid().ToString();
        var legacyProduct = new
        {
            id = productId,
            franchiseId,
            name = "Legacy Mumbai Indians Jersey",
            description = "Legacy product document without a discriminator",
            productType = "Jersey",
            variants = new[]
            {
                new { id = variantId, sku = $"MI-LEGACY-{Guid.NewGuid():N}", size = "M", editionSize = (int?)null, isActive = true }
            },
            price = 1999m,
            isActive = true,
            createdAtUtc = DateTime.UtcNow,
            updatedAtUtc = DateTime.UtcNow
        };

        try
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(legacyProduct)));
            using var response = await _container.CreateItemStreamAsync(stream, new PartitionKey(franchiseId));
            Assert.True(response.IsSuccessStatusCode);

            var page = await _repository.GetPageAsync(franchiseId, "Jersey", "legacy", 20, null, activeOnly: true);

            var product = Assert.Single(page.Items, item => item.Id == productId);
            Assert.Equal(legacyProduct.name, product.Name);
        }
        finally
        {
            using var response = await _container.DeleteItemStreamAsync(productId, new PartitionKey(franchiseId));
        }
    }

    [Fact]
    public async Task Should_Preserve_Product_ImageUrl()
    {
        var imageUrl = "https://example.test/mi-home-jersey.png";
        var product = CreateProduct("MI", "Mumbai Indians Jersey", imageUrl: imageUrl);

        try
        {
            await _repository.AddAsync(product);
            var restored = await _repository.GetByIdAsync(product.FranchiseId, product.Id);

            Assert.NotNull(restored);
            Assert.Equal(imageUrl, restored.ImageUrl);
        }
        finally
        {
            await DeleteProductAsync(product.Id, product.FranchiseId);
        }
    }

    [Fact]
    public async Task Should_Return_Only_Products_Belonging_To_Requested_Franchise()
    {
        var miProduct = CreateProduct(
            franchiseId: "MI",
            name: "Mumbai Indians Jersey");

        var cskProduct = CreateProduct(
            franchiseId: "CSK",
            name: "Chennai Super Kings Jersey");

        try
        {
            await _repository.AddAsync(miProduct);
            await _repository.AddAsync(cskProduct);

            var result = await _repository.GetByFranchiseAsync("MI");

            Assert.Contains(result, product => product.Id == miProduct.Id);
            Assert.DoesNotContain(result, product => product.Id == cskProduct.Id);
        }
        finally
        {
            await DeleteProductAsync(miProduct.Id, miProduct.FranchiseId);
            await DeleteProductAsync(cskProduct.Id, cskProduct.FranchiseId);
        }
    }

    [Fact]
    public async Task Should_Return_Only_Active_Products()
    {
        var activeProduct = CreateProduct(
            franchiseId: "MI",
            name: "Active Jersey",
            isActive: true);

        var inactiveProduct = CreateProduct(
            franchiseId: "MI",
            name: "Inactive Jersey",
            isActive: false);

        try
        {
            await _repository.AddAsync(activeProduct);
            await _repository.AddAsync(inactiveProduct);

            var result = await _repository.GetByFranchiseAsync(
                "MI",
                activeOnly: true);

            Assert.Contains(result, product => product.Id == activeProduct.Id);
            Assert.DoesNotContain(result, product => product.Id == inactiveProduct.Id);
        }
        finally
        {
            await DeleteProductAsync(activeProduct.Id, activeProduct.FranchiseId);
            await DeleteProductAsync(inactiveProduct.Id, inactiveProduct.FranchiseId);
        }
    }

    [Fact]
    public async Task Should_Reject_Duplicate_Product_Id_In_Same_Franchise()
    {
        var product = CreateProduct(
            franchiseId: "MI",
            name: "Mumbai Indians Jersey");

        try
        {
            await _repository.AddAsync(product);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _repository.AddAsync(product));
        }
        finally
        {
            await DeleteProductAsync(product.Id, product.FranchiseId);
        }
    }

    [Fact]
    public async Task Should_Reject_Duplicate_Sku_In_Same_Franchise_Atomically()
    {
        var first = CreateProduct("MI", "SKU owner");
        var duplicate = new Product(Guid.NewGuid().ToString(), "MI", "Duplicate SKU", null, "Jersey",
            [new ProductVariant(Guid.NewGuid().ToString(), first.Variants.First().SKU, "L")], 1999m, true);

        try
        {
            await _repository.AddAsync(first);
            await Assert.ThrowsAsync<InvalidOperationException>(() => _repository.AddAsync(duplicate));
            Assert.Null(await _repository.GetByIdAsync("MI", duplicate.Id));
        }
        finally
        {
            await DeleteProductAsync(first.Id, first.FranchiseId);
            await DeleteSkuRegistrationAsync(first.FranchiseId, first.Variants.First().SKU);
        }
    }

    private static Product CreateProduct(
        string franchiseId,
        string name,
        bool isActive = true,
        string? imageUrl = null)
    {
        var productId = Guid.NewGuid().ToString();

        return new Product(
            productId,
            franchiseId,
            name,
            "Official franchise merchandise",
            "Jersey",
            [
                new ProductVariant(
                    $"{productId}-VARIANT-001",
                    $"{franchiseId}-{productId[..8]}-JERSEY-M",
                    "M",
                    isActive: true)
            ],
            1999m,
            isActive,
            imageUrl);
    }

    private async Task DeleteSkuRegistrationAsync(string franchiseId, string sku)
    {
        var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(sku.Trim().ToUpperInvariant()));
        var id = $"sku-{Convert.ToHexString(hash).ToLowerInvariant()}";
        try { await _container.DeleteItemAsync<object>(id, new PartitionKey(franchiseId)); }
        catch (CosmosException exception) when (exception.StatusCode == System.Net.HttpStatusCode.NotFound) { }
    }

    private async Task DeleteProductAsync(
        string productId,
        string franchiseId)
    {
        var product = await _repository.GetByIdAsync(franchiseId, productId);
        if (product is not null)
        {
            foreach (var variant in product.Variants)
                await DeleteSkuRegistrationAsync(franchiseId, variant.SKU);
        }
        using var response = await _container.DeleteItemStreamAsync(productId, new PartitionKey(franchiseId));
    }
}
