using global::IplMerchandise.Domain.Entities;

namespace IplMerchandise.Domain.Tests.Entities;

public sealed class FranchiseTests
{
   
    [Fact]
    public void Constructor_Should_Create_Franchise_With_Valid_Values()
    {
        var franchise = new Franchise(
            "franchise-001",
            "Mumbai Indians",
            "mi",
            "Mumbai Indians merchandise",
            "https://example.com/mi.png",
            true);

        Assert.Equal("franchise-001", franchise.Id);
        Assert.Equal("Mumbai Indians", franchise.Name);
        Assert.Equal("MI", franchise.Code);
        Assert.Equal("Mumbai Indians merchandise", franchise.Description);
        Assert.Equal("https://example.com/mi.png", franchise.LogoUrl);
        Assert.True(franchise.IsActive);
    }

    [Fact]
    public void Constructor_Should_Normalize_Input_Values()
    {
        var franchise = new Franchise(
            " franchise-001 ",
            " Mumbai Indians ",
            " mi ",
            " Description ",
            " https://example.com/mi.png ",
            true);

        Assert.Equal("franchise-001", franchise.Id);
        Assert.Equal("Mumbai Indians", franchise.Name);
        Assert.Equal("MI", franchise.Code);
        Assert.Equal("Description", franchise.Description);
        Assert.Equal("https://example.com/mi.png", franchise.LogoUrl);
    }

   
    [Fact]
    public void Constructor_Should_Allow_Null_Optional_Properties()
    {
        var franchise = new Franchise(
            "franchise-001",
            "Mumbai Indians",
            "MI",
            null,
            null,
            true);

        Assert.Null(franchise.Description);
        Assert.Null(franchise.LogoUrl);
    }

    [Fact]
    public void Constructor_Should_Throw_When_Id_Is_Empty()
    {
        Assert.Throws<ArgumentException>(() =>
            new Franchise("", "Mumbai Indians", "MI", null, null, true));
    }

  
    [Fact]
    public void Constructor_Should_Throw_When_Name_Is_Empty()
    {
        Assert.Throws<ArgumentException>(() =>
            new Franchise("franchise-001", "", "MI", null, null, true));
    }

    [Fact]
    public void Constructor_Should_Throw_When_Code_Is_Empty()
    {
        Assert.Throws<ArgumentException>(() =>
            new Franchise("franchise-001", "Mumbai Indians", "", null, null, true));
    }

    [Fact]
    public void Activate_Should_Set_IsActive_To_True()
    {
        var franchise = new Franchise(
            "franchise-001",
            "Mumbai Indians",
            "MI",
            null,
            null,
            false);

        franchise.Activate();

        Assert.True(franchise.IsActive);
    }

   
    [Fact]
    public void Deactivate_Should_Set_IsActive_To_False()
    {
        var franchise = new Franchise(
            "franchise-001",
            "Mumbai Indians",
            "MI",
            null,
            null,
            true);

        franchise.Deactivate();

        Assert.False(franchise.IsActive);
    }
}
