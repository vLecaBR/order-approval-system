using Microsoft.Extensions.Options;
using OrderApproval.Api.Domain;
using OrderApproval.Api.Domain.Pricing;

namespace OrderApproval.UnitTests.Domain.Pricing;

public class PricingStrategyFactoryTests
{
    [Fact]
    public void GetStrategy_RegularCustomer_ReturnsRegularPricing()
    {
        var factory = CreateFactory(new PricingOptions());

        var strategy = factory.GetStrategy(CustomerType.Regular);

        Assert.IsType<RegularPricing>(strategy);
    }

    [Fact]
    public void GetStrategy_PreferredCustomer_ReturnsPreferredCustomerPricing()
    {
        var factory = CreateFactory(new PricingOptions());

        var strategy = factory.GetStrategy(CustomerType.Preferred);

        Assert.IsType<PreferredCustomerPricing>(strategy);
    }

    [Fact]
    public void GetStrategy_PreferredCustomer_UsesConfiguredDiscountRate()
    {
        var factory = CreateFactory(new PricingOptions { PreferredDiscountRate = 0.25m });
        var order = TestOrders.WithItems((3, 100m), (2, 50m));

        var price = factory.GetStrategy(CustomerType.Preferred).CalculateTotal(order.Items);

        Assert.Equal(100.00m, price.Discount);
        Assert.Equal(300.00m, price.Total);
    }

    [Fact]
    public void GetStrategy_SameOrderDifferentCustomerTypes_PricesThroughTheBaseType()
    {
        var factory = CreateFactory(new PricingOptions());
        var order = TestOrders.WithItems((3, 100m), (2, 50m));

        PricingStrategy regular = factory.GetStrategy(CustomerType.Regular);
        PricingStrategy preferred = factory.GetStrategy(CustomerType.Preferred);

        Assert.Equal(400.00m, regular.CalculateTotal(order.Items).Total);
        Assert.Equal(360.00m, preferred.CalculateTotal(order.Items).Total);
    }

    [Fact]
    public void GetStrategy_UnknownCustomerType_Throws()
    {
        var factory = CreateFactory(new PricingOptions());

        Assert.Throws<ArgumentOutOfRangeException>(() => factory.GetStrategy((CustomerType)99));
    }

    private static PricingStrategyFactory CreateFactory(PricingOptions options) =>
        new(Options.Create(options));
}
