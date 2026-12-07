namespace OrderApproval.Api.Domain.Pricing;

public sealed class PreferredCustomerPricing : PricingStrategy
{
    private readonly decimal _discountRate;

    public PreferredCustomerPricing(decimal discountRate)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(discountRate);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(discountRate, 1m);

        _discountRate = discountRate;
    }

    protected override decimal CalculateDiscount(decimal subtotal) => subtotal * _discountRate;
}
