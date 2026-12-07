namespace OrderApproval.Api.Domain.Pricing;

/// <summary>
/// Prices an order in fixed steps: subtotal, discount, total.
/// Subclasses decide only how the discount is calculated.
/// </summary>
public abstract class PricingStrategy
{
    public PriceBreakdown CalculateTotal(IReadOnlyCollection<OrderItem> items)
    {
        var subtotal = CalculateSubtotal(items);
        var discount = Round(CalculateDiscount(subtotal));

        return new PriceBreakdown(GetType().Name, subtotal, discount, subtotal - discount);
    }

    protected static decimal CalculateSubtotal(IReadOnlyCollection<OrderItem> items) =>
        Round(items.Sum(item => item.LineTotal));

    protected abstract decimal CalculateDiscount(decimal subtotal);

    private static decimal Round(decimal amount) =>
        Math.Round(amount, 2, MidpointRounding.AwayFromZero);
}
