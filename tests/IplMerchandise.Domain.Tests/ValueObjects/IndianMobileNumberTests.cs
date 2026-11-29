using IplMerchandise.Domain.ValueObjects;

namespace IplMerchandise.Domain.Tests.ValueObjects;

public sealed class IndianMobileNumberTests
{
    [Theory]
    [InlineData("9876543210", "9876543210")]
    [InlineData("+91 9876543210", "9876543210")]
    [InlineData("91-9876543210", "9876543210")]
    [InlineData("(98765) 43210", "9876543210")]
    public void TryNormalize_Should_ReturnCanonicalTenDigitNumber(string input, string expected)
    {
        Assert.Equal(expected, IndianMobileNumber.TryNormalize(input));
    }

    [Theory]
    [InlineData("5876543210")]
    [InlineData("987654321")]
    [InlineData("+1 9876543210")]
    [InlineData("98765abc10")]
    [InlineData("９８７６５４３２１０")]
    public void TryNormalize_Should_RejectInvalidNumber(string input)
    {
        Assert.Null(IndianMobileNumber.TryNormalize(input));
    }
}
