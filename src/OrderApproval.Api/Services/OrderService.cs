using OrderApproval.Api.Common;
using OrderApproval.Api.Contracts;
using OrderApproval.Api.Domain;
using OrderApproval.Api.Domain.Pricing;
using OrderApproval.Api.Infrastructure;
using OrderApproval.Api.Integration;
using OrderApproval.Api.Repositories;

namespace OrderApproval.Api.Services;

public sealed class OrderService(
    IOrderRepository orders,
    ICustomerRepository customers,
    IPricingStrategyFactory pricingStrategies,
    IOrderEvaluationClient evaluationClient,
    OrderProcessingLock processingLock,
    TimeProvider timeProvider,
    ILogger<OrderService> logger) : IOrderService
{
    public async Task<Result<OrderResponse>> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var customerResult = await ResolveCustomerAsync(request, cancellationToken);
        if (!customerResult.IsSuccess)
        {
            return customerResult.Error;
        }

        var customer = customerResult.Value;
        var order = new Order(orders.NextId(), customer.Id, timeProvider.GetUtcNow().UtcDateTime);

        foreach (var item in request.Items ?? [])
        {
            order.AddItem(item.ProductName ?? string.Empty, item.Quantity, item.UnitPrice);
        }

        await orders.AddAsync(order, cancellationToken);
        customer.AddOrder(order);

        return ToResponse(order, customer);
    }

    public async Task<Result<OrderResponse>> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var order = await orders.FindByIdAsync(id, cancellationToken);
        if (order is null)
        {
            return OrderErrors.NotFound(id);
        }

        return await ToResponseAsync(order, cancellationToken);
    }

    public async Task<IReadOnlyList<OrderResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var responses = new List<OrderResponse>();

        foreach (var order in await orders.ListAsync(cancellationToken))
        {
            responses.Add(await ToResponseAsync(order, cancellationToken));
        }

        return responses;
    }

    public async Task<Result<OrderResponse>> ProcessAsync(int id, CancellationToken cancellationToken)
    {
        var order = await orders.FindByIdAsync(id, cancellationToken);
        if (order is null)
        {
            return OrderErrors.NotFound(id);
        }

        using var processing = await processingLock.TryAcquireAsync(id, cancellationToken);
        if (processing is null)
        {
            return OrderErrors.AlreadyProcessing(id);
        }

        if (order.Status != OrderStatus.Pending)
        {
            return OrderErrors.NotPending(id, order.Status);
        }

        logger.LogInformation("Processing order {OrderId}", id);

        var evaluation = await evaluationClient.EvaluateAsync(id, cancellationToken);
        if (!evaluation.IsSuccess)
        {
            logger.LogWarning(
                "Order {OrderId} stays {Status}, evaluation failed with {ErrorType}: {ErrorDetail}",
                id,
                order.Status,
                evaluation.Error.Type,
                evaluation.Error.Detail);

            return evaluation.Error;
        }

        var (decision, reason) = evaluation.Value;
        logger.LogInformation("Order {OrderId} evaluated as {Decision}: {Reason}", id, decision, reason);

        var applied = order.ApplyDecision(decision, reason, timeProvider.GetUtcNow().UtcDateTime);
        if (!applied.IsSuccess)
        {
            return applied.Error;
        }

        return await ToResponseAsync(order, cancellationToken);
    }

    private async Task<Result<Customer>> ResolveCustomerAsync(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        if (request.CustomerId is { } customerId)
        {
            var existing = await customers.FindByIdAsync(customerId, cancellationToken);
            if (existing is null)
            {
                return OrderErrors.UnknownCustomer(customerId);
            }

            return existing;
        }

        if (request.Customer is not { Name: { } name, CustomerType: { } customerType })
        {
            throw new ArgumentException("The request must reference or describe a customer.", nameof(request));
        }

        var customer = new Customer(customers.NextId(), name, customerType);
        await customers.AddAsync(customer, cancellationToken);

        return customer;
    }

    private async Task<OrderResponse> ToResponseAsync(Order order, CancellationToken cancellationToken)
    {
        var customer = await customers.FindByIdAsync(order.CustomerId, cancellationToken)
            ?? throw new InvalidOperationException($"Order {order.Id} references missing customer {order.CustomerId}.");

        return ToResponse(order, customer);
    }

    private OrderResponse ToResponse(Order order, Customer customer)
    {
        var price = pricingStrategies.GetStrategy(customer.CustomerType).CalculateTotal(order.Items);

        return new OrderResponse(
            order.Id,
            order.Status,
            order.CreatedAt,
            new CustomerResponse(customer.Id, customer.Name, customer.CustomerType),
            [.. order.Items.Select(item => new OrderItemResponse(
                item.Id, item.ProductName, item.Quantity, item.UnitPrice, item.LineTotal))],
            price.Strategy,
            price.Subtotal,
            price.Discount,
            price.Total,
            order.DecisionReason,
            order.ProcessedAt);
    }
}
