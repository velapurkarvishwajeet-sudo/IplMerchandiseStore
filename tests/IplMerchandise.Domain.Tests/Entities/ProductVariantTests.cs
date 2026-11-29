
using IplMerchandise.Domain.Entities;
using Xunit;

namespace IplMerchandise.Domain.Tests.Entities;

public sealed class ProductVariantTests
{
    [Fact]
    public void Constructor_Should_Create_Valid_Variant()
    {
        var variant = CreateVariant();

        Assert.Equal("VARIANT-001", variant.Id);
        Assert.Equal("MI-JERSEY-M", variant.SKU);
        Assert.Equal("M", variant.Size);
        Assert.Equal(1000, variant.EditionSize);
        Assert.True(variant.IsActive);
    }

    [Fact]
    public void Constructor_Should_Allow_Null_Size_And_EditionSize()
    {
        var variant = new ProductVariant(
            "VARIANT-001",
            "MI-CAP");

        Assert.Null(variant.Size);
        Assert.Null(variant.EditionSize);
    }

    [Fact]
    public void Constructor_Should_Reject_Empty_Identifier()
    {
        Assert.Throws<ArgumentException>(
            () => new ProductVariant("", "MI-JERSEY-M"));
    }

    [Fact]
    public void Constructor_Should_Reject_Empty_SKU()
    {
        Assert.Throws<ArgumentException>(
            () => new ProductVariant("VARIANT-001", ""));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_Should_Reject_NonPositive_EditionSize(int editionSize)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateVariant(editionSize: editionSize));
    }

    [Fact]
    public void Activate_Should_Set_IsActive_To_True()
    {
        var variant = CreateVariant(isActive: false);

        variant.Activate();

        Assert.True(variant.IsActive);
    }

    [Fact]
    public void Deactivate_Should_Set_IsActive_To_False()
    {
        var variant = CreateVariant();

        variant.Deactivate();

        Assert.False(variant.IsActive);
    }

    [Fact]
    public void Constructor_Should_Trim_Values()
    {
        var variant = new ProductVariant(
            " VARIANT-001 ",
            " MI-JERSEY-M ",
            " M ");

        Assert.Equal("VARIANT-001", variant.Id);
        Assert.Equal("MI-JERSEY-M", variant.SKU);
        Assert.Equal("M", variant.Size);
    }

    private static ProductVariant CreateVariant(
        int? editionSize = 1000,
        bool isActive = true)
    {
        return new ProductVariant(
            "VARIANT-001",
            "MI-JERSEY-M",
            "M",
            editionSize,
            isActive);
    }
}
