using System.Globalization;
using OrderApproval.Api.Domain.Pricing;

namespace OrderApproval.UnitTests.Domain.Pricing;

public class PreferredCustomerPricingTests
{
    private readonly PreferredCustomerPricing _pricing = new(0.10m);

    [Fact]
    public void CalculateTotal_SeveralItems_AppliesDiscountRate()
    {
        var order = TestOrders.WithItems((3, 100m), (2, 50m));

        var price = _pricing.CalculateTotal(order.Items);

        Assert.Equal(new PriceBreakdown("PreferredCustomerPricing", 400.00m, 40.00m, 360.00m), price);
    }

    [Fact]
    public void CalculateTotal_DiscountAtMidpoint_RoundsAwayFromZero()
    {
        var order = TestOrders.WithItems((3, 33.35m));

        var price = _pricing.CalculateTotal(order.Items);

        Assert.Equal(100.05m, price.Subtotal);
        Assert.Equal(10.01m, price.Discount);
        Assert.Equal(90.04m, price.Total);
    }

    [Fact]
    public void CalculateTotal_ZeroRate_KeepsSubtotal()
    {
        var order = TestOrders.WithItems((3, 100m));

        var price = new PreferredCustomerPricing(0m).CalculateTotal(order.Items);

        Assert.Equal(300.00m, price.Total);
    }

    [Theory]
    [InlineData("-0.01")]
    [InlineData("1.01")]
    public void Constructor_RateOutsideZeroToOne_Throws(string rate)
    {
        var discountRate = decimal.Parse(rate, CultureInfo.InvariantCulture);

        Assert.Throws<ArgumentOutOfRangeException>(() => new PreferredCustomerPricing(discountRate));
    }
}
