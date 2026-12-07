using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using OrderApproval.Api.Domain;

namespace OrderApproval.IntegrationTests;

public sealed class ProcessOrderEndpointTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public ProcessOrderEndpointTests() => _client = _factory.CreateClient();

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task Process_PendingOrder_StoresTheDecisionAndReason()
    {
        var ct = TestContext.Current.CancellationToken;
        var id = await _client.CreateOrderAsync(OrderRequests.RegularCustomerId, ct);
        _factory.Evaluation.Returns(OrderStatus.RequiresApproval, "Amount exceeds 5000");

        var response = await _client.ProcessOrderAsync(id, ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
        Assert.Equal("RequiresApproval", body.GetProperty("status").GetString());
        Assert.Equal("Amount exceeds 5000", body.GetProperty("decisionReason").GetString());
        var stored = await _client.GetFromJsonAsync<JsonElement>($"/api/orders/{id}", ct);
        Assert.Equal("RequiresApproval", stored.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Process_AlreadyProcessedOrder_ReturnsConflictWithoutCallingEvaluation()
    {
        var ct = TestContext.Current.CancellationToken;
        var id = await _client.CreateOrderAsync(OrderRequests.RegularCustomerId, ct);
        await _client.ProcessOrderAsync(id, ct);

        var response = await _client.ProcessOrderAsync(id, ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(1, _factory.Evaluation.Calls);
    }

    [Fact]
    public async Task Process_UnknownOrder_ReturnsNotFoundWithoutCallingEvaluation()
    {
        var ct = TestContext.Current.CancellationToken;

        var response = await _client.ProcessOrderAsync(999, ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(0, _factory.Evaluation.Calls);
    }

    [Theory]
    [InlineData(StatusCodes.Status502BadGateway)]
    [InlineData(StatusCodes.Status503ServiceUnavailable)]
    [InlineData(StatusCodes.Status504GatewayTimeout)]
    public async Task Process_EvaluationFails_ReturnsTheGatewayErrorAndKeepsOrderPending(int statusCode)
    {
        var ct = TestContext.Current.CancellationToken;
        var id = await _client.CreateOrderAsync(OrderRequests.RegularCustomerId, ct);
        _factory.Evaluation.FailsWith(statusCode);

        var response = await _client.ProcessOrderAsync(id, ct);

        Assert.Equal((HttpStatusCode)statusCode, response.StatusCode);
        var stored = await _client.GetFromJsonAsync<JsonElement>($"/api/orders/{id}", ct);
        Assert.Equal("Pending", stored.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Process_AfterEvaluationRecovers_ApprovesTheOrder()
    {
        var ct = TestContext.Current.CancellationToken;
        var id = await _client.CreateOrderAsync(OrderRequests.RegularCustomerId, ct);
        _factory.Evaluation.FailsWith(StatusCodes.Status503ServiceUnavailable);
        await _client.ProcessOrderAsync(id, ct);
        _factory.Evaluation.Returns(OrderStatus.Approved, "Amount within auto-approval limit");

        var response = await _client.ProcessOrderAsync(id, ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
        Assert.Equal("Approved", body.GetProperty("status").GetString());
    }
}
