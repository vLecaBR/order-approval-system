using OrderApproval.Api.Domain;

namespace OrderApproval.Api.Contracts;

public sealed record CreateOrderRequest(
    int? CustomerId,
    CreateCustomerRequest? Customer,
    IReadOnlyList<CreateOrderItemRequest>? Items);

public sealed record CreateCustomerRequest(string? Name, CustomerType? CustomerType);

public sealed record CreateOrderItemRequest(string? ProductName, int Quantity, decimal UnitPrice);
