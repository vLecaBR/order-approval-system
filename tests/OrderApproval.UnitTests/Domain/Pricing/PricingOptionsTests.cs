using System.Globalization;
using OrderApproval.Api.Domain.Pricing;

namespace OrderApproval.UnitTests.Domain.Pricing;

public class PricingOptionsTests
{
    [Fact]
    public void PreferredDiscountRate_NotConfigured_DefaultsToTenPercent()
    {
        var options = new PricingOptions();

        Assert.Equal(0.10m, options.PreferredDiscountRate);
        Assert.True(options.HasValidDiscountRate);
    }

    [Theory]
    [InlineData("0", true)]
    [InlineData("1", true)]
    [InlineData("-0.01", false)]
    [InlineData("1.01", false)]
    public void HasValidDiscountRate_RateAroundTheLimits_AcceptsOnlyZeroToOne(string rate, bool expected)
    {
        var options = new PricingOptions
        {
            PreferredDiscountRate = decimal.Parse(rate, CultureInfo.InvariantCulture)
        };

        Assert.Equal(expected, options.HasValidDiscountRate);
    }
}
