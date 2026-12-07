using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OrderApproval.Api.Common;
using OrderApproval.Api.Domain;
using OrderApproval.Api.Integration;

namespace OrderApproval.UnitTests.Integration;

public class NodeRedOrderEvaluationClientTests
{
    [Theory]
    [InlineData("Approved", OrderStatus.Approved)]
    [InlineData("Rejected", OrderStatus.Rejected)]
    [InlineData("RequiresApproval", OrderStatus.RequiresApproval)]
    public async Task EvaluateAsync_KnownDecision_ReturnsDecisionAndReason(string decision, OrderStatus expected)
    {
        var handler = StubHttpMessageHandler.Returning(
            HttpStatusCode.OK, $$"""{ "orderId": 7, "decision": "{{decision}}", "reason": "Decided by the workflow" }""");

        var result = await CreateClient(handler).EvaluateAsync(7, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(new OrderEvaluation(expected, "Decided by the workflow"), result.Value);
    }

    [Fact]
    public async Task EvaluateAsync_AnyOrder_PostsOrderIdToTheEvaluatePath()
    {
        var handler = StubHttpMessageHandler.Returning(
            HttpStatusCode.OK, """{ "orderId": 7, "decision": "Approved", "reason": "ok" }""");

        await CreateClient(handler).EvaluateAsync(7, TestContext.Current.CancellationToken);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(new Uri("http://node-red.test/evaluate-order"), request.Uri);
        Assert.Equal("""{"orderId":7}""", request.Body);
    }

    [Fact]
    public async Task EvaluateAsync_DecisionWithoutReason_ReturnsDecision()
    {
        var handler = StubHttpMessageHandler.Returning(HttpStatusCode.OK, """{ "orderId": 7, "decision": "Approved" }""");

        var result = await CreateClient(handler).EvaluateAsync(7, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(new OrderEvaluation(OrderStatus.Approved, null), result.Value);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadGateway)]
    public async Task EvaluateAsync_NonSuccessStatus_ReturnsBadGateway(HttpStatusCode statusCode)
    {
        var handler = StubHttpMessageHandler.Returning(statusCode, """{ "orderId": 7, "error": "Order not found" }""");

        var result = await CreateClient(handler).EvaluateAsync(7, TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(EvaluationErrors.UnexpectedStatus(statusCode), result.Error);
        Assert.Equal(ErrorType.BadGateway, result.Error.Type);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("<html>Bad Gateway</html>")]
    [InlineData("""{ "orderId": 7, "decision": """)]
    [InlineData("""{ "orderId": "seven", "decision": "Approved" }""")]
    public async Task EvaluateAsync_BodyIsNotTheExpectedJson_ReturnsBadGateway(string body)
    {
        var handler = StubHttpMessageHandler.Returning(HttpStatusCode.OK, body);

        var result = await CreateClient(handler).EvaluateAsync(7, TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(EvaluationErrors.InvalidBody, result.Error);
        Assert.Equal(ErrorType.BadGateway, result.Error.Type);
    }

    [Theory]
    [InlineData("""{ "orderId": 8, "decision": "Approved", "reason": "ok" }""")]
    [InlineData("""{ "decision": "Approved", "reason": "ok" }""")]
    public async Task EvaluateAsync_ResponseForAnotherOrder_ReturnsBadGateway(string body)
    {
        var handler = StubHttpMessageHandler.Returning(HttpStatusCode.OK, body);

        var result = await CreateClient(handler).EvaluateAsync(7, TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.BadGateway, result.Error.Type);
        Assert.Contains("instead of order 7", result.Error.Detail);
    }

    [Theory]
    [InlineData("""{ "orderId": 7, "decision": "Pending" }""")]
    [InlineData("""{ "orderId": 7, "decision": "approved" }""")]
    [InlineData("""{ "orderId": 7, "decision": "Escalated" }""")]
    [InlineData("""{ "orderId": 7, "decision": "1" }""")]
    [InlineData("""{ "orderId": 7 }""")]
    public async Task EvaluateAsync_UnknownDecision_ReturnsBadGateway(string body)
    {
        var handler = StubHttpMessageHandler.Returning(HttpStatusCode.OK, body);

        var result = await CreateClient(handler).EvaluateAsync(7, TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(EvaluationErrors.UnknownDecision, result.Error);
        Assert.Equal(ErrorType.BadGateway, result.Error.Type);
    }

    [Fact]
    public async Task EvaluateAsync_ServiceUnreachable_ReturnsServiceUnavailable()
    {
        var handler = new StubHttpMessageHandler((_, _) => throw new HttpRequestException("Connection refused"));

        var result = await CreateClient(handler).EvaluateAsync(7, TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(EvaluationErrors.Unavailable, result.Error);
        Assert.Equal(ErrorType.ServiceUnavailable, result.Error.Type);
    }

    [Fact]
    public async Task EvaluateAsync_ServiceSlowerThanTimeout_ReturnsGatewayTimeout()
    {
        var handler = new StubHttpMessageHandler(async (_, cancellationToken) =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        var client = CreateClient(handler, timeout: TimeSpan.FromMilliseconds(50));

        var result = await client.EvaluateAsync(7, TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.GatewayTimeout, result.Error.Type);
    }

    [Fact]
    public async Task EvaluateAsync_CallerCancels_PropagatesCancellation()
    {
        using var caller = new CancellationTokenSource();
        var handler = new StubHttpMessageHandler(async (_, cancellationToken) =>
        {
            await caller.CancelAsync();
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CreateClient(handler).EvaluateAsync(7, caller.Token));
    }

    private static NodeRedOrderEvaluationClient CreateClient(StubHttpMessageHandler handler, TimeSpan? timeout = null)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://node-red.test"),
            Timeout = timeout ?? TimeSpan.FromSeconds(10)
        };

        return new NodeRedOrderEvaluationClient(
            httpClient, Options.Create(new NodeRedOptions()), NullLogger<NodeRedOrderEvaluationClient>.Instance);
    }
}
