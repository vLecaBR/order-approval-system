using OrderApproval.Api.Domain.Pricing;

namespace OrderApproval.UnitTests.Domain.Pricing;

public class RegularPricingTests
{
    private readonly RegularPricing _pricing = new();

    [Fact]
    public void CalculateTotal_SeveralItems_ReturnsSubtotalWithoutDiscount()
    {
        var order = TestOrders.WithItems((3, 100m), (2, 50m));

        var price = _pricing.CalculateTotal(order.Items);

        Assert.Equal(new PriceBreakdown("RegularPricing", 400.00m, 0m, 400.00m), price);
    }

    [Fact]
    public void CalculateTotal_SubtotalAtMidpoint_RoundsAwayFromZero()
    {
        var order = TestOrders.WithItems((1, 10.005m));

        var price = _pricing.CalculateTotal(order.Items);

        Assert.Equal(10.01m, price.Subtotal);
        Assert.Equal(10.01m, price.Total);
    }

    [Fact]
    public void CalculateTotal_NoItems_ReturnsZero()
    {
        var order = TestOrders.Empty();

        var price = _pricing.CalculateTotal(order.Items);

        Assert.Equal(0m, price.Total);
    }
}
