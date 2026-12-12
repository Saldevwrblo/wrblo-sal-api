using Xunit;
using Wrblo.SAL.Shared.Utilities;

namespace Wrblo.SAL.Test;

public sealed class ValidationConstantsTests
{
    #region Cost Validation Tests

    [Fact]
    public void IsValidCost_WithZero_ReturnsFalse()
    {
        var result = ValidationConstants.IsValidCost(0);
        Assert.False(result);
    }

    [Fact]
    public void IsValidCost_WithNegative_ReturnsFalse()
    {
        var result = ValidationConstants.IsValidCost(-10m);
        Assert.False(result);
    }

    [Fact]
    public void IsValidCost_WithMinimum_ReturnsTrue()
    {
        var result = ValidationConstants.IsValidCost(ValidationConstants.MinimumCost);
        Assert.True(result);
    }

    [Fact]
    public void IsValidCost_WithValidAmount_ReturnsTrue()
    {
        var result = ValidationConstants.IsValidCost(99.99m);
        Assert.True(result);
    }

    [Fact]
    public void IsValidCost_WithMaximum_ReturnsTrue()
    {
        var result = ValidationConstants.IsValidCost(ValidationConstants.MaximumCost);
        Assert.True(result);
    }

    #endregion

    #region Donation Amount Validation Tests

    [Fact]
    public void IsValidDonationAmount_WithZero_ReturnsFalse()
    {
        var result = ValidationConstants.IsValidDonationAmount(0);
        Assert.False(result);
    }

    [Fact]
    public void IsValidDonationAmount_WithNegative_ReturnsFalse()
    {
        var result = ValidationConstants.IsValidDonationAmount(-50m);
        Assert.False(result);
    }

    [Fact]
    public void IsValidDonationAmount_WithMinimum_ReturnsTrue()
    {
        var result = ValidationConstants.IsValidDonationAmount(ValidationConstants.MinimumDonationAmount);
        Assert.True(result);
    }

    [Fact]
    public void IsValidDonationAmount_WithValidAmount_ReturnsTrue()
    {
        var result = ValidationConstants.IsValidDonationAmount(1000.50m);
        Assert.True(result);
    }

    #endregion

    #region Currency Code Validation Tests

    [Fact]
    public void IsValidCurrencyCode_WithNull_ReturnsFalse()
    {
        var result = ValidationConstants.IsValidCurrencyCode(null);
        Assert.False(result);
    }

    [Fact]
    public void IsValidCurrencyCode_WithEmpty_ReturnsFalse()
    {
        var result = ValidationConstants.IsValidCurrencyCode(string.Empty);
        Assert.False(result);
    }

    [Fact]
    public void IsValidCurrencyCode_WithWhitespace_ReturnsFalse()
    {
        var result = ValidationConstants.IsValidCurrencyCode("   ");
        Assert.False(result);
    }

    [Fact]
    public void IsValidCurrencyCode_WithTwoLetters_ReturnsFalse()
    {
        var result = ValidationConstants.IsValidCurrencyCode("US");
        Assert.False(result);
    }

    [Fact]
    public void IsValidCurrencyCode_WithFourLetters_ReturnsFalse()
    {
        var result = ValidationConstants.IsValidCurrencyCode("USDA");
        Assert.False(result);
    }

    [Fact]
    public void IsValidCurrencyCode_WithLowercase_ReturnsFalse()
    {
        var result = ValidationConstants.IsValidCurrencyCode("usd");
        Assert.False(result);
    }

    [Fact]
    public void IsValidCurrencyCode_WithValidCode_ReturnsTrue()
    {
        var result = ValidationConstants.IsValidCurrencyCode("USD");
        Assert.True(result);
    }

    [Theory]
    [InlineData("EUR")]
    [InlineData("GBP")]
    [InlineData("JPY")]
    [InlineData("AUD")]
    public void IsValidCurrencyCode_WithVariousValidCodes_ReturnsTrue(string code)
    {
        var result = ValidationConstants.IsValidCurrencyCode(code);
        Assert.True(result);
    }

    [Fact]
    public void IsValidCurrencyCode_WithNumbers_ReturnsFalse()
    {
        var result = ValidationConstants.IsValidCurrencyCode("US1");
        Assert.False(result);
    }

    #endregion

    #region Provider Identifier Validation Tests

    [Fact]
    public void IsValidProviderIdentifier_WithNull_ReturnsFalse()
    {
        var result = ValidationConstants.IsValidProviderIdentifier(null);
        Assert.False(result);
    }

    [Fact]
    public void IsValidProviderIdentifier_WithEmpty_ReturnsFalse()
    {
        var result = ValidationConstants.IsValidProviderIdentifier(string.Empty);
        Assert.False(result);
    }

    [Fact]
    public void IsValidProviderIdentifier_WithWhitespace_ReturnsFalse()
    {
        var result = ValidationConstants.IsValidProviderIdentifier("   ");
        Assert.False(result);
    }

    [Fact]
    public void IsValidProviderIdentifier_WithValidLowercase_ReturnsTrue()
    {
        var result = ValidationConstants.IsValidProviderIdentifier("stripe");
        Assert.True(result);
    }

    [Fact]
    public void IsValidProviderIdentifier_WithNumbers_ReturnsTrue()
    {
        var result = ValidationConstants.IsValidProviderIdentifier("provider2");
        Assert.True(result);
    }

    [Fact]
    public void IsValidProviderIdentifier_WithHyphens_ReturnsTrue()
    {
        var result = ValidationConstants.IsValidProviderIdentifier("my-provider");
        Assert.True(result);
    }

    [Fact]
    public void IsValidProviderIdentifier_WithUnderscores_ReturnsTrue()
    {
        var result = ValidationConstants.IsValidProviderIdentifier("my_provider");
        Assert.True(result);
    }

    [Fact]
    public void IsValidProviderIdentifier_WithUppercase_ReturnsFalse()
    {
        var result = ValidationConstants.IsValidProviderIdentifier("Stripe");
        Assert.False(result);
    }

    [Fact]
    public void IsValidProviderIdentifier_WithSpecialCharacters_ReturnsFalse()
    {
        var result = ValidationConstants.IsValidProviderIdentifier("stripe!");
        Assert.False(result);
    }

    [Fact]
    public void IsValidProviderIdentifier_TooLong_ReturnsFalse()
    {
        var longProvider = new string('a', 51);
        var result = ValidationConstants.IsValidProviderIdentifier(longProvider);
        Assert.False(result);
    }

    #endregion

    #region String Normalization Tests

    [Fact]
    public void NormalizeString_WithNull_ReturnsEmpty()
    {
        var result = ValidationConstants.NormalizeString(null);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void NormalizeString_WithEmpty_ReturnsEmpty()
    {
        var result = ValidationConstants.NormalizeString(string.Empty);
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void NormalizeString_WithWhitespace_ReturnsEmpty()
    {
        var result = ValidationConstants.NormalizeString("   ");
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void NormalizeString_WithLeadingWhitespace_RemovesIt()
    {
        var result = ValidationConstants.NormalizeString("  hello");
        Assert.Equal("hello", result);
    }

    [Fact]
    public void NormalizeString_WithTrailingWhitespace_RemovesIt()
    {
        var result = ValidationConstants.NormalizeString("hello  ");
        Assert.Equal("hello", result);
    }

    [Fact]
    public void NormalizeString_WithMultipleInternalSpaces_CollapsesToOne()
    {
        var result = ValidationConstants.NormalizeString("hello    world");
        Assert.Equal("hello world", result);
    }

    [Fact]
    public void NormalizeString_WithTabsAndNewlines_CollapsesToSpace()
    {
        var result = ValidationConstants.NormalizeString("hello\t\nworld");
        Assert.Equal("hello world", result);
    }

    [Fact]
    public void NormalizeString_WithValidInput_ReturnsTrimmedAndCollapsed()
    {
        var result = ValidationConstants.NormalizeString("  Campaign   Name  ");
        Assert.Equal("Campaign Name", result);
    }

    #endregion
}
