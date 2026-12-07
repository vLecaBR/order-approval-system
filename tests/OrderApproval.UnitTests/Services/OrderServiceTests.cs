using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using OrderApproval.Api.Common;
using OrderApproval.Api.Contracts;
using OrderApproval.Api.Domain;
using OrderApproval.Api.Domain.Pricing;
using OrderApproval.Api.Infrastructure;
using OrderApproval.Api.Repositories;
using OrderApproval.Api.Services;

namespace OrderApproval.UnitTests.Services;

public class OrderServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 14, 0, 0, TimeSpan.Zero);

    private static readonly IReadOnlyList<CreateOrderItemRequest> Items =
    [
        new("Industrial Sensor", 3, 100m),
        new("Cable Kit", 2, 50m)
    ];

    private readonly InMemoryCustomerRepository _customers = new();
    private readonly InMemoryOrderRepository _orders = new();
    private readonly OrderService _service;

    public OrderServiceTests()
    {
        _service = new OrderService(
            _orders,
            _customers,
            new PricingStrategyFactory(Options.Create(new PricingOptions())),
            new FakeOrderEvaluationClient(),
            new OrderProcessingLock(),
            new FakeTimeProvider(Now),
            NullLogger<OrderService>.Instance);
    }

    [Fact]
    public async Task CreateAsync_NewCustomer_CreatesCustomerAndPendingOrder()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var request = new CreateOrderRequest(null, new CreateCustomerRequest("Maria Silva", CustomerType.Preferred), Items);

        var result = await _service.CreateAsync(request, cancellationToken);

        Assert.True(result.IsSuccess);
        var customer = Assert.Single(await _customers.ListAsync(cancellationToken));
        Assert.Equal("Maria Silva", customer.Name);
        Assert.Equal(CustomerType.Preferred, customer.CustomerType);
        Assert.Equal(new CustomerResponse(customer.Id, "Maria Silva", CustomerType.Preferred), result.Value.Customer);
        Assert.Equal(OrderStatus.Pending, result.Value.Status);
        Assert.Null(result.Value.DecisionReason);
        Assert.Null(result.Value.ProcessedAt);
    }

    [Fact]
    public async Task CreateAsync_NewCustomer_LinksOrderToCustomer()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var request = new CreateOrderRequest(null, new CreateCustomerRequest("Maria Silva", CustomerType.Preferred), Items);

        var result = await _service.CreateAsync(request, cancellationToken);

        var customer = Assert.Single(await _customers.ListAsync(cancellationToken));
        var order = Assert.Single(customer.Orders);
        Assert.Equal(result.Value.Id, order.Id);
        Assert.Equal(customer.Id, order.CustomerId);
        Assert.Same(order, await _orders.FindByIdAsync(order.Id, cancellationToken));
    }

    [Fact]
    public async Task CreateAsync_ExistingCustomer_LinksOrderWithoutCreatingCustomer()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var customer = await AddCustomerAsync(CustomerType.Regular);

        var result = await _service.CreateAsync(new CreateOrderRequest(customer.Id, null, Items), cancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(customer.Id, result.Value.Customer.Id);
        Assert.Single(await _customers.ListAsync(cancellationToken));
        Assert.Equal(result.Value.Id, Assert.Single(customer.Orders).Id);
    }

    [Fact]
    public async Task CreateAsync_UnknownCustomerId_ReturnsUnprocessableAndCreatesNothing()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var result = await _service.CreateAsync(new CreateOrderRequest(999, null, Items), cancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Unprocessable, result.Error.Type);
        Assert.Empty(await _orders.ListAsync(cancellationToken));
        Assert.Empty(await _customers.ListAsync(cancellationToken));
    }

    [Fact]
    public async Task CreateAsync_RegularCustomer_ChargesSubtotal()
    {
        var customer = await AddCustomerAsync(CustomerType.Regular);

        var result = await _service.CreateAsync(
            new CreateOrderRequest(customer.Id, null, Items), TestContext.Current.CancellationToken);

        Assert.Equal("RegularPricing", result.Value.PricingStrategy);
        Assert.Equal(400.00m, result.Value.Subtotal);
        Assert.Equal(0m, result.Value.Discount);
        Assert.Equal(400.00m, result.Value.TotalAmount);
    }

    [Fact]
    public async Task CreateAsync_PreferredCustomer_AppliesDiscount()
    {
        var customer = await AddCustomerAsync(CustomerType.Preferred);

        var result = await _service.CreateAsync(
            new CreateOrderRequest(customer.Id, null, Items), TestContext.Current.CancellationToken);

        Assert.Equal("PreferredCustomerPricing", result.Value.PricingStrategy);
        Assert.Equal(400.00m, result.Value.Subtotal);
        Assert.Equal(40.00m, result.Value.Discount);
        Assert.Equal(360.00m, result.Value.TotalAmount);
    }

    [Fact]
    public async Task CreateAsync_SeveralItems_ReturnsItemsWithLineTotals()
    {
        var customer = await AddCustomerAsync(CustomerType.Regular);

        var result = await _service.CreateAsync(
            new CreateOrderRequest(customer.Id, null, Items), TestContext.Current.CancellationToken);

        Assert.Equal(
            [
                new OrderItemResponse(1, "Industrial Sensor", 3, 100m, 300m),
                new OrderItemResponse(2, "Cable Kit", 2, 50m, 100m)
            ],
            result.Value.Items);
    }

    [Fact]
    public async Task CreateAsync_AnyOrder_StampsCreatedAtFromTheClockInUtc()
    {
        var customer = await AddCustomerAsync(CustomerType.Regular);

        var result = await _service.CreateAsync(
            new CreateOrderRequest(customer.Id, null, Items), TestContext.Current.CancellationToken);

        Assert.Equal(Now.UtcDateTime, result.Value.CreatedAt);
        Assert.Equal(DateTimeKind.Utc, result.Value.CreatedAt.Kind);
    }

    [Fact]
    public async Task GetByIdAsync_ExistingOrder_ReturnsTheCreatedOrder()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var customer = await AddCustomerAsync(CustomerType.Preferred);
        var created = await _service.CreateAsync(new CreateOrderRequest(customer.Id, null, Items), cancellationToken);

        var result = await _service.GetByIdAsync(created.Value.Id, cancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(created.Value.Id, result.Value.Id);
        Assert.Equal(created.Value.Customer, result.Value.Customer);
        Assert.Equal(created.Value.Items, result.Value.Items);
        Assert.Equal(360.00m, result.Value.TotalAmount);
    }

    [Fact]
    public async Task GetByIdAsync_UnknownOrder_ReturnsNotFound()
    {
        var result = await _service.GetByIdAsync(999, TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(OrderErrors.NotFound(999), result.Error);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task ListAsync_SeveralOrders_ReturnsThemInCreationOrder()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var customer = await AddCustomerAsync(CustomerType.Regular);
        var first = await _service.CreateAsync(new CreateOrderRequest(customer.Id, null, Items), cancellationToken);
        var second = await _service.CreateAsync(new CreateOrderRequest(customer.Id, null, Items), cancellationToken);

        var orders = await _service.ListAsync(cancellationToken);

        Assert.Equal([first.Value.Id, second.Value.Id], orders.Select(order => order.Id));
    }

    private async Task<Customer> AddCustomerAsync(CustomerType customerType)
    {
        var customer = new Customer(_customers.NextId(), "John Doe", customerType);
        await _customers.AddAsync(customer, TestContext.Current.CancellationToken);

        return customer;
    }
}
