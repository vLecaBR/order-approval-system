namespace OrderApproval.Api.Domain.Pricing;

public interface IPricingStrategyFactory
{
    PricingStrategy GetStrategy(CustomerType customerType);
}
