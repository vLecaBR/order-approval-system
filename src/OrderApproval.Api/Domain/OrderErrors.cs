using OrderApproval.Api.Common;

namespace OrderApproval.Api.Domain;

public static class OrderErrors
{
    public static Error NotFound(int orderId) =>
        new(ErrorType.NotFound, "Order not found", $"Order {orderId} was not found.");

    public static Error UnknownCustomer(int customerId) =>
        new(ErrorType.Unprocessable, "Customer not found", $"Customer {customerId} does not exist.");

    public static Error NotPending(int orderId, OrderStatus currentStatus) =>
        new(ErrorType.Conflict, "Order already processed", $"Order {orderId} is {currentStatus} and can no longer be processed.");

    public static Error AlreadyProcessing(int orderId) =>
        new(ErrorType.Conflict, "Order is being processed", $"Order {orderId} is already being processed by another request.");

    public static Error InvalidDecision(OrderStatus decision) =>
        new(ErrorType.Validation, "Invalid decision", $"{decision} is not a final order decision.");
}
