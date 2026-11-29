using System.ComponentModel.DataAnnotations;
using IplMerchandise.Api.Contracts.Cart;
using IplMerchandise.Api.Contracts.Customers;
using IplMerchandise.Api.Contracts.Inventory;
using IplMerchandise.Api.Contracts.Products;
using IplMerchandise.Domain.Enums;

namespace IplMerchandise.Integration.Tests.Validation;

public sealed class ApiRequestValidationTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public void AddCartItemRequest_ShouldRejectQuantityOutsideOneToTen(int quantity)
    {
        var request = new AddCartItemRequest
        {
            FranchiseId = "MI",
            ProductId = "product-1",
            VariantId = "variant-1",
            Quantity = quantity
        };

        Assert.False(IsValid(request));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    public void AddCartItemRequest_ShouldAcceptQuantityBoundaries(int quantity)
    {
        var request = new AddCartItemRequest
        {
            FranchiseId = "MI",
            ProductId = "product-1",
            VariantId = "variant-1",
            Quantity = quantity
        };

        Assert.True(IsValid(request));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public void UpdateCartItemQuantityRequest_ShouldRejectQuantityOutsideOneToTen(int quantity)
    {
        var request = new UpdateCartItemQuantityRequest { Quantity = quantity };

        Assert.False(IsValid(request));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    public void UpdateCartItemQuantityRequest_ShouldAcceptQuantityBoundaries(int quantity)
    {
        var request = new UpdateCartItemQuantityRequest { Quantity = quantity };

        Assert.True(IsValid(request));
    }

    [Fact]
    public void AddCustomerAddressRequest_ShouldAcceptValidAliasForIndianStateCode()
    {
        var request = new AddCustomerAddressRequest
        {
            AddressLine1 = "1 Stadium Road",
            City = "Bhubaneswar",
            StateCode = "OR",
            PostalCode = "751001"
        };

        Assert.True(IsValid(request));
    }

    [Fact]
    public void AddCustomerAddressRequest_ShouldRejectUnknownIndianStateCode()
    {
        var request = new AddCustomerAddressRequest
        {
            AddressLine1 = "1 Stadium Road",
            City = "Mumbai",
            StateCode = "XX",
            PostalCode = "400001"
        };

        Assert.False(IsValid(request));
    }

    [Fact]
    public void UpdateCustomerProfileRequest_ShouldRejectNonIndianPhoneNumber()
    {
        var request = new UpdateCustomerProfileRequest
        {
            FullName = "Test Customer",
            PhoneNumber = "+1 2125551212"
        };

        Assert.False(IsValid(request));
    }

    [Fact]
    public void CreateProductRequest_ShouldRejectPriceWithMoreThanTwoDecimalPlaces()
    {
        var request = new CreateProductRequest
        {
            FranchiseId = "MI",
            Name = "Mumbai Indians merchandise",
            ProductType = "Other",
            Price = 199.999m,
            Variants =
            [
                new CreateProductVariantRequest
                {
                    Id = "c1c37bc2-3cb6-4f2f-9f7a-74f29d0a11a6",
                    SKU = "MI-COLLECTIBLE"
                }
            ]
        };

        Assert.False(IsValid(request));
    }

    [Fact]
    public void CreateProductRequest_ShouldRejectUnsupportedProductType()
    {
        var request = new CreateProductRequest
        {
            FranchiseId = "MI",
            Name = "Unsupported type product",
            ProductType = "Collectible",
            Price = 199.99m,
            Variants =
            [
                new CreateProductVariantRequest
                {
                    Id = "c1c37bc2-3cb6-4f2f-9f7a-74f29d0a11a6",
                    SKU = "MI-UNSUPPORTED"
                }
            ]
        };

        Assert.False(IsValid(request));
    }

    [Theory]
    [InlineData("Jersey")]
    [InlineData("Cap")]
    [InlineData("Flag")]
    [InlineData("Signed Photograph")]
    [InlineData("Other")]
    public void CreateProductRequest_ShouldAcceptSupportedProductTypes(string productType)
    {
        var request = new CreateProductRequest
        {
            FranchiseId = "MI",
            Name = "Supported product",
            ProductType = productType,
            Price = 199.99m,
            Variants =
            [
                new CreateProductVariantRequest
                {
                    Id = "c1c37bc2-3cb6-4f2f-9f7a-74f29d0a11a6",
                    SKU = "MI-SUPPORTED"
                }
            ]
        };

        Assert.True(IsValid(request));
    }

    [Theory]
    [InlineData("Scarf")]
    [InlineData("Collectible")]
    public void UpdateProductRequest_ShouldAllowPreservingExistingProductTypes(string productType)
    {
        var request = new UpdateProductRequest
        {
            Name = "Existing merchandise",
            ProductType = productType,
            Price = 199.99m,
            Variants =
            [
                new CreateProductVariantRequest
                {
                    Id = "c1c37bc2-3cb6-4f2f-9f7a-74f29d0a11a6",
                    SKU = "MI-EXISTING"
                }
            ]
        };

        Assert.True(IsValid(request));
    }

    [Fact]
    public void UpdateProductPriceRequest_ShouldRejectPriceWithMoreThanTwoDecimalPlaces()
    {
        var request = new UpdateProductPriceRequest
        {
            Price = 199.999m,
            ChangeReason = PriceChangeReason.AdministrativeUpdate
        };

        Assert.False(IsValid(request));
    }

    [Fact]
    public void UpdateProductPriceRequest_ShouldRejectUnknownChangeReason()
    {
        var request = new UpdateProductPriceRequest
        {
            Price = 199.99m,
            ChangeReason = (PriceChangeReason)999
        };

        Assert.False(IsValid(request));
    }

    [Fact]
    public void AdjustInventoryStockRequest_ShouldRejectUnknownChangeReason()
    {
        var request = new AdjustInventoryStockRequest
        {
            FranchiseId = "MI",
            ProductId = "product-1",
            VariantId = "variant-1",
            OnHandQuantity = 1,
            ChangeReason = (InventoryChangeReason)999
        };

        Assert.False(IsValid(request));
    }

    [Fact]
    public void AdjustInventoryStockRequest_ShouldAcceptZeroOnHandQuantity()
    {
        var request = new AdjustInventoryStockRequest
        {
            FranchiseId = "MI",
            ProductId = "product-1",
            VariantId = "variant-1",
            OnHandQuantity = 0,
            ChangeReason = InventoryChangeReason.ManualAdjustment
        };

        Assert.True(IsValid(request));
    }

    [Fact]
    public void AdjustInventoryStockRequest_ShouldRejectNegativeOnHandQuantity()
    {
        var request = new AdjustInventoryStockRequest
        {
            FranchiseId = "MI",
            ProductId = "product-1",
            VariantId = "variant-1",
            OnHandQuantity = -1,
            ChangeReason = InventoryChangeReason.ManualAdjustment
        };

        Assert.False(IsValid(request));
    }

    [Fact]
    public void CreateProductVariantRequest_ShouldRequireGuidIdentifier()
    {
        var request = new CreateProductVariantRequest
        {
            Id = "VARIANT-001",
            SKU = "TEAM-COLLECTIBLE"
        };

        Assert.False(IsValid(request));
    }

    [Fact]
    public void CreateProductVariantRequest_ShouldAcceptGuidIdentifier()
    {
        var request = new CreateProductVariantRequest
        {
            Id = "c1c37bc2-3cb6-4f2f-9f7a-74f29d0a11a6",
            SKU = "TEAM-COLLECTIBLE"
        };

        Assert.True(IsValid(request));
    }

    private static bool IsValid(object instance)
    {
        var results = new List<ValidationResult>();
        return Validator.TryValidateObject(
            instance,
            new ValidationContext(instance),
            results,
            validateAllProperties: true);
    }
}
