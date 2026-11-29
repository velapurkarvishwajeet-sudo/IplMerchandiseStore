using IplMerchandise.Domain.ValueObjects;

namespace IplMerchandise.Domain.Tests.ValueObjects;

public sealed class IndianStateCodeTests
{
    [Theory]
    [InlineData("mh", "MH")]
    [InlineData("OR", "OD")]
    [InlineData("UT", "UK")]
    [InlineData("CT", "CG")]
    [InlineData("DH", "DD")]
    public void TryNormalize_Should_ReturnCanonicalCode(string input, string expected)
    {
        Assert.Equal(expected, IndianStateCode.TryNormalize(input));
    }

    [Theory]
    [InlineData("XX")]
    [InlineData("M")]
    [InlineData("")]
    public void TryNormalize_Should_RejectInvalidCode(string input)
    {
        Assert.Null(IndianStateCode.TryNormalize(input));
    }
}
