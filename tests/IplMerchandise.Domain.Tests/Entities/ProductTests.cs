
using IplMerchandise.Domain.Entities;
using Xunit;

namespace IplMerchandise.Domain.Tests.Entities;

public sealed class ProductTests
{
    [Fact]
    public void Constructor_Should_Create_Valid_Product()
    {
        var product = CreateProduct();

        Assert.Equal("PRODUCT-001", product.Id);
        Assert.Equal("MI", product.FranchiseId);
        Assert.Equal("Mumbai Indians Jersey", product.Name);
        Assert.Equal("Jersey", product.ProductType);
        Assert.Equal(1999m, product.Price);
        Assert.True(product.IsActive);
        Assert.Single(product.Variants);
        Assert.True(product.CreatedAtUtc.Kind == DateTimeKind.Utc);
        Assert.Equal(product.CreatedAtUtc, product.UpdatedAtUtc);
    }

    [Fact]
    public void Constructor_Should_PreserveValidImageUrl()
    {
        var imageUrl = "https://example.test/mi-home-jersey.png";
        var product = CreateProduct(imageUrl: imageUrl);

        Assert.Equal(imageUrl, product.ImageUrl);
    }

    [Fact]
    public void Constructor_Should_RejectNonHttpImageUrl()
    {
        Assert.Throws<ArgumentException>(() => CreateProduct(imageUrl: "file:///product.png"));
    }

    [Fact]
    public void Constructor_Should_Reject_Empty_ProductId()
    {
        Assert.Throws<ArgumentException>(
            () => CreateProduct(id: ""));
    }

    [Fact]
    public void Constructor_Should_Reject_Empty_FranchiseId()
    {
        Assert.Throws<ArgumentException>(
            () => CreateProduct(franchiseId: ""));
    }

    [Fact]
    public void Constructor_Should_Reject_Empty_Name()
    {
        Assert.Throws<ArgumentException>(
            () => CreateProduct(name: ""));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1.001)]
    public void Constructor_Should_Reject_Invalid_Price(decimal price)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateProduct(price: price));
    }

    [Fact]
    public void Constructor_Should_Require_AtLeast_One_Variant()
    {
        Assert.Throws<ArgumentException>(
            () => CreateProduct(variants: []));
    }

    [Fact]
    public void Constructor_Should_Reject_Duplicate_VariantIds()
    {
        var variants = new[]
        {
            CreateVariant("VARIANT-001", "SKU-001"),
            CreateVariant("VARIANT-001", "SKU-002")
        };

        Assert.Throws<ArgumentException>(
            () => CreateProduct(variants: variants));
    }

    [Fact]
    public void Constructor_Should_Reject_Duplicate_SKUs()
    {
        var variants = new[]
        {
            CreateVariant("VARIANT-001", "SKU-001"),
            CreateVariant("VARIANT-002", "SKU-001")
        };

        Assert.Throws<ArgumentException>(
            () => CreateProduct(variants: variants));
    }

    [Fact]
    public void UpdateDetails_Should_Update_Product_Information()
    {
        var product = CreateProduct();

        product.UpdateDetails(
            "MI Training Jersey",
            "Updated description",
            "Training Apparel");

        Assert.Equal("MI Training Jersey", product.Name);
        Assert.Equal("Updated description", product.Description);
        Assert.Equal("Training Apparel", product.ProductType);
    }

    [Fact]
    public void UpdateDetails_Should_Reject_Empty_Name()
    {
        var product = CreateProduct();

        Assert.Throws<ArgumentException>(
            () => product.UpdateDetails("", null, "Jersey"));
    }

    [Fact]
    public void UpdatePrice_Should_Update_Product_Price()
    {
        var product = CreateProduct();

        product.UpdatePrice(2499m);

        Assert.Equal(2499m, product.Price);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1.001)]
    public void UpdatePrice_Should_Reject_Invalid_Price(decimal price)
    {
        var product = CreateProduct();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => product.UpdatePrice(price));
    }

    [Fact]
    public void AddVariant_Should_Add_New_Variant()
    {
        var product = CreateProduct();

        product.AddVariant(
            CreateVariant("VARIANT-002", "MI-JERSEY-L"));

        Assert.Equal(2, product.Variants.Count);
    }

    [Fact]
    public void AddVariant_Should_Reject_Duplicate_VariantId()
    {
        var product = CreateProduct();

        Assert.Throws<InvalidOperationException>(
            () => product.AddVariant(
                CreateVariant("VARIANT-001", "ANOTHER-SKU")));
    }

    [Fact]
    public void AddVariant_Should_Reject_Duplicate_SKU()
    {
        var product = CreateProduct();

        Assert.Throws<InvalidOperationException>(
            () => product.AddVariant(
                CreateVariant("VARIANT-002", "MI-JERSEY-M")));
    }

    [Fact]
    public void AddVariant_Should_Reject_Null_Variant()
    {
        var product = CreateProduct();

        Assert.Throws<ArgumentNullException>(
            () => product.AddVariant(null!));
    }

    [Fact]
    public void DeactivateVariant_Should_Deactivate_Existing_Variant()
    {
        var product = CreateProduct();

        product.DeactivateVariant("VARIANT-001");

        Assert.False(product.Variants.Single().IsActive);
    }

    [Fact]
    public void ActivateVariant_Should_Activate_Existing_Variant()
    {
        var product = CreateProduct(
            variants:
            [
                CreateVariant(
                    "VARIANT-001",
                    "MI-JERSEY-M",
                    isActive: false)
            ]);

        product.ActivateVariant("VARIANT-001");

        Assert.True(product.Variants.Single().IsActive);
    }

    [Fact]
    public void DeactivateVariant_Should_Throw_When_Variant_Does_Not_Exist()
    {
        var product = CreateProduct();

        Assert.Throws<InvalidOperationException>(
            () => product.DeactivateVariant("UNKNOWN"));
    }

    [Fact]
    public void Deactivate_Should_Set_Product_Inactive()
    {
        var product = CreateProduct();

        product.Deactivate();

        Assert.False(product.IsActive);
    }

    [Fact]
    public void Activate_Should_Set_Product_Active()
    {
        var product = CreateProduct(isActive: false);

        product.Activate();

        Assert.True(product.IsActive);
    }

    [Fact]
    public void Variants_Should_Not_Allow_External_Collection_Modification()
    {
        var product = CreateProduct();

        Assert.IsNotType<List<ProductVariant>>(product.Variants);
    }

    private static Product CreateProduct(
        string id = "PRODUCT-001",
        string franchiseId = "MI",
        string name = "Mumbai Indians Jersey",
        decimal price = 1999m,
        bool isActive = true,
        IEnumerable<ProductVariant>? variants = null,
        string? imageUrl = null)
    {
        return new Product(
            id,
            franchiseId,
            name,
            "Official Mumbai Indians jersey",
            "Jersey",
            variants ?? [CreateVariant("VARIANT-001", "MI-JERSEY-M")],
            price,
            isActive,
            imageUrl);
    }

    private static ProductVariant CreateVariant(
        string id,
        string sku,
        string? size = "M",
        int? editionSize = null,
        bool isActive = true)
    {
        return new ProductVariant(
            id,
            sku,
            size,
            editionSize,
            isActive);
    }
}
