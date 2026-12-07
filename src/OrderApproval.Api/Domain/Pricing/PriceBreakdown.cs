namespace OrderApproval.Api.Domain.Pricing;

public sealed record PriceBreakdown(string Strategy, decimal Subtotal, decimal Discount, decimal Total);
