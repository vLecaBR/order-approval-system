namespace OrderApproval.Api.Domain.Pricing;

public sealed class RegularPricing : PricingStrategy
{
    protected override decimal CalculateDiscount(decimal subtotal) => 0m;
}
