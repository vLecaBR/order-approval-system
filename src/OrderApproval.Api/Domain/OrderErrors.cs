using OrderApproval.Api.Common;

namespace OrderApproval.Api.Domain;

public static class OrderErrors
{
    public static Error NotPending(int orderId, OrderStatus currentStatus) =>
        new("Order.NotPending", $"Order {orderId} is {currentStatus} and can no longer be processed.");

    public static Error InvalidDecision(OrderStatus decision) =>
        new("Order.InvalidDecision", $"{decision} is not a final order decision.");
}
