using OrderApproval.Api.Domain;

namespace OrderApproval.Api.Contracts;

public sealed record OrderResponse(
    int Id,
    OrderStatus Status,
    DateTime CreatedAt,
    CustomerResponse Customer,
    IReadOnlyList<OrderItemResponse> Items,
    string PricingStrategy,
    decimal Subtotal,
    decimal Discount,
    decimal TotalAmount,
    string? DecisionReason,
    DateTime? ProcessedAt);

public sealed record OrderItemResponse(int Id, string ProductName, int Quantity, decimal UnitPrice, decimal LineTotal);
