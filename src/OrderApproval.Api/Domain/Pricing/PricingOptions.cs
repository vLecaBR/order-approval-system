namespace OrderApproval.Api.Domain.Pricing;

public sealed class PricingOptions
{
    public const string SectionName = "Pricing";

    public decimal PreferredDiscountRate { get; init; } = 0.10m;

    public bool HasValidDiscountRate => PreferredDiscountRate is >= 0m and <= 1m;
}
