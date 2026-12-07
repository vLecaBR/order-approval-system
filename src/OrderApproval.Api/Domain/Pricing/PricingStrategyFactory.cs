using Microsoft.Extensions.Options;

namespace OrderApproval.Api.Domain.Pricing;

public sealed class PricingStrategyFactory(IOptions<PricingOptions> options) : IPricingStrategyFactory
{
    private readonly RegularPricing _regular = new();
    private readonly PreferredCustomerPricing _preferred = new(options.Value.PreferredDiscountRate);

    public PricingStrategy GetStrategy(CustomerType customerType) => customerType switch
    {
        CustomerType.Regular => _regular,
        CustomerType.Preferred => _preferred,
        _ => throw new ArgumentOutOfRangeException(
            nameof(customerType), customerType, "No pricing strategy exists for this customer type.")
    };
}
