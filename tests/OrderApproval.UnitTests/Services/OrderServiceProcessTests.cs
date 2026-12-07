using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using OrderApproval.Api.Common;
using OrderApproval.Api.Contracts;
using OrderApproval.Api.Domain;
using OrderApproval.Api.Domain.Pricing;
using OrderApproval.Api.Infrastructure;
using OrderApproval.Api.Integration;
using OrderApproval.Api.Repositories;
using OrderApproval.Api.Services;

namespace OrderApproval.UnitTests.Services;

public class OrderServiceProcessTests
{
    private static readonly DateTimeOffset CreatedAt = new(2026, 12, 7, 14, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan TimeUntilProcessing = TimeSpan.FromSeconds(70);

    private readonly InMemoryCustomerRepository _customers = new();
    private readonly InMemoryOrderRepository _orders = new();
    private readonly FakeOrderEvaluationClient _evaluationClient = new();
    private readonly FakeTimeProvider _timeProvider = new(CreatedAt);
    private readonly OrderService _service;

    public OrderServiceProcessTests()
    {
        _service = new OrderService(
            _orders,
            _customers,
            new PricingStrategyFactory(Options.Create(new PricingOptions())),
            _evaluationClient,
            new OrderProcessingLock(),
            _timeProvider,
            NullLogger<OrderService>.Instance);
    }

    [Theory]
    [InlineData(OrderStatus.Approved)]
    [InlineData(OrderStatus.Rejected)]
    [InlineData(OrderStatus.RequiresApproval)]
    public async Task ProcessAsync_EvaluationSucceeds_RecordsDecisionReasonAndTime(OrderStatus decision)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var orderId = await CreateOrderAsync();
        _evaluationClient.Returns(new OrderEvaluation(decision, "Decided by the workflow"));
        _timeProvider.Advance(TimeUntilProcessing);

        var result = await _service.ProcessAsync(orderId, cancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(decision, result.Value.Status);
        Assert.Equal("Decided by the workflow", result.Value.DecisionReason);
        Assert.Equal((CreatedAt + TimeUntilProcessing).UtcDateTime, result.Value.ProcessedAt);
        Assert.Equal(decision, (await _orders.FindByIdAsync(orderId, cancellationToken))!.Status);
        Assert.Equal([orderId], _evaluationClient.EvaluatedOrderIds);
    }

    [Theory]
    [InlineData(ErrorType.BadGateway)]
    [InlineData(ErrorType.ServiceUnavailable)]
    [InlineData(ErrorType.GatewayTimeout)]
    public async Task ProcessAsync_EvaluationFails_ReturnsErrorAndKeepsOrderPending(ErrorType errorType)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var orderId = await CreateOrderAsync();
        var failure = new Error(errorType, "Order evaluation failed", "The workflow did not decide.");
        _evaluationClient.Returns(failure);

        var result = await _service.ProcessAsync(orderId, cancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(failure, result.Error);
        var order = await _orders.FindByIdAsync(orderId, cancellationToken);
        Assert.Equal(OrderStatus.Pending, order!.Status);
        Assert.Null(order.DecisionReason);
        Assert.Null(order.ProcessedAt);
    }

    [Fact]
    public async Task ProcessAsync_RetryAfterFailure_ProcessesOrder()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var orderId = await CreateOrderAsync();
        _evaluationClient.Returns(EvaluationErrors.Unavailable);
        await _service.ProcessAsync(orderId, cancellationToken);
        _evaluationClient.Returns(new OrderEvaluation(OrderStatus.Approved, "Amount within auto-approval limit"));

        var result = await _service.ProcessAsync(orderId, cancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(OrderStatus.Approved, result.Value.Status);
        Assert.Equal(2, _evaluationClient.Calls);
    }

    [Theory]
    [InlineData(OrderStatus.Approved)]
    [InlineData(OrderStatus.Rejected)]
    [InlineData(OrderStatus.RequiresApproval)]
    public async Task ProcessAsync_OrderAlreadyProcessed_ReturnsConflictWithoutCallingClient(OrderStatus firstDecision)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var orderId = await CreateOrderAsync();
        _evaluationClient.Returns(new OrderEvaluation(firstDecision, "First decision"));
        await _service.ProcessAsync(orderId, cancellationToken);
        _evaluationClient.Returns(new OrderEvaluation(OrderStatus.Approved, "Second decision"));

        var result = await _service.ProcessAsync(orderId, cancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(OrderErrors.NotPending(orderId, firstDecision), result.Error);
        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        Assert.Equal(1, _evaluationClient.Calls);
        var order = await _orders.FindByIdAsync(orderId, cancellationToken);
        Assert.Equal(firstDecision, order!.Status);
        Assert.Equal("First decision", order.DecisionReason);
    }

    [Fact]
    public async Task ProcessAsync_UnknownOrder_ReturnsNotFoundWithoutCallingClient()
    {
        var result = await _service.ProcessAsync(999, TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(OrderErrors.NotFound(999), result.Error);
        Assert.Equal(0, _evaluationClient.Calls);
    }

    [Fact]
    public async Task ProcessAsync_SameOrderConcurrently_CallsClientOnceAndRejectsTheSecondRequest()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var orderId = await CreateOrderAsync();
        var evaluationStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var evaluation = new TaskCompletionSource<Result<OrderEvaluation>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        _evaluationClient.OnEvaluate = (_, _) =>
        {
            evaluationStarted.SetResult();
            return evaluation.Task;
        };

        var first = _service.ProcessAsync(orderId, cancellationToken);
        await evaluationStarted.Task.WaitAsync(cancellationToken);
        var second = await _service.ProcessAsync(orderId, cancellationToken);
        evaluation.SetResult(new OrderEvaluation(OrderStatus.RequiresApproval, "Amount exceeds the limit"));
        var firstResult = await first;

        Assert.False(second.IsSuccess);
        Assert.Equal(OrderErrors.AlreadyProcessing(orderId), second.Error);
        Assert.Equal(ErrorType.Conflict, second.Error.Type);
        Assert.True(firstResult.IsSuccess);
        Assert.Equal(OrderStatus.RequiresApproval, firstResult.Value.Status);
        Assert.Equal(1, _evaluationClient.Calls);
    }

    [Fact]
    public async Task ProcessAsync_DifferentOrdersConcurrently_ProcessesBoth()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var firstOrderId = await CreateOrderAsync();
        var secondOrderId = await CreateOrderAsync();
        var evaluation = new TaskCompletionSource<Result<OrderEvaluation>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        _evaluationClient.OnEvaluate = (_, _) => evaluation.Task;

        var first = _service.ProcessAsync(firstOrderId, cancellationToken);
        var second = _service.ProcessAsync(secondOrderId, cancellationToken);
        evaluation.SetResult(new OrderEvaluation(OrderStatus.Approved, "Amount within auto-approval limit"));
        var results = await Task.WhenAll(first, second);

        Assert.All(results, result => Assert.True(result.IsSuccess));
        Assert.Equal(2, _evaluationClient.Calls);
    }

    [Fact]
    public async Task ProcessAsync_EvaluationCancelled_KeepsOrderPendingAndAllowsRetry()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var orderId = await CreateOrderAsync();
        _evaluationClient.OnEvaluate = (_, _) => throw new OperationCanceledException();

        await Assert.ThrowsAsync<OperationCanceledException>(() => _service.ProcessAsync(orderId, cancellationToken));
        _evaluationClient.Returns(new OrderEvaluation(OrderStatus.Approved, "Amount within auto-approval limit"));
        var retry = await _service.ProcessAsync(orderId, cancellationToken);

        Assert.True(retry.IsSuccess);
        Assert.Equal(OrderStatus.Approved, retry.Value.Status);
    }

    private async Task<int> CreateOrderAsync()
    {
        var request = new CreateOrderRequest(
            null,
            new CreateCustomerRequest("John Doe", CustomerType.Regular),
            [new CreateOrderItemRequest("Cable Kit", 4, 450.00m)]);

        var created = await _service.CreateAsync(request, TestContext.Current.CancellationToken);

        return created.Value.Id;
    }
}
