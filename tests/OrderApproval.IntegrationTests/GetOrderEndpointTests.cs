using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace OrderApproval.IntegrationTests;

public sealed class GetOrderEndpointTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public GetOrderEndpointTests() => _client = _factory.CreateClient();

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task Get_ExistingOrder_ReturnsOkWithEnumsAsStrings()
    {
        var ct = TestContext.Current.CancellationToken;
        var id = await _client.CreateOrderAsync(OrderRequests.PreferredCustomerId, ct);

        var response = await _client.GetAsync($"/api/orders/{id}", ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
        Assert.Equal(id, body.GetProperty("id").GetInt32());
        Assert.Equal("Pending", body.GetProperty("status").GetString());
        Assert.Equal("Preferred", body.GetProperty("customer").GetProperty("customerType").GetString());
        Assert.Equal(360m, body.GetProperty("totalAmount").GetDecimal());
        Assert.Equal(2, body.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task Get_UnknownOrder_ReturnsNotFoundAsProblemDetails()
    {
        var ct = TestContext.Current.CancellationToken;

        var response = await _client.GetAsync("/api/orders/999", ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
        Assert.Equal(404, body.GetProperty("status").GetInt32());
        Assert.Equal("Order not found", body.GetProperty("title").GetString());
    }
}
