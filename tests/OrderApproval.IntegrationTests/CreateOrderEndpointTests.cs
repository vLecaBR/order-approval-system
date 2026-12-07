using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace OrderApproval.IntegrationTests;

public sealed class CreateOrderEndpointTests : IDisposable
{
    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public CreateOrderEndpointTests() => _client = _factory.CreateClient();

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task Post_RegularCustomer_ReturnsCreatedWithLocationAndFullTotal()
    {
        var ct = TestContext.Current.CancellationToken;

        var response = await _client.PostOrderAsync(
            new { customerId = OrderRequests.RegularCustomerId, items = OrderRequests.SampleItems }, ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
        Assert.Equal(400m, body.GetProperty("totalAmount").GetDecimal());
        Assert.Equal("Pending", body.GetProperty("status").GetString());
        Assert.EndsWith($"/api/orders/{body.GetProperty("id").GetInt32()}", response.Headers.Location?.AbsolutePath);
    }

    [Fact]
    public async Task Post_PreferredCustomer_ReturnsCreatedWithDiscountedTotal()
    {
        var ct = TestContext.Current.CancellationToken;

        var response = await _client.PostOrderAsync(
            new { customerId = OrderRequests.PreferredCustomerId, items = OrderRequests.SampleItems }, ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
        Assert.Equal(360m, body.GetProperty("totalAmount").GetDecimal());
        Assert.NotNull(response.Headers.Location);
    }

    [Fact]
    public async Task Post_InlineCustomer_CreatesTheCustomerAndTheOrder()
    {
        var ct = TestContext.Current.CancellationToken;

        var response = await _client.PostOrderAsync(
            new
            {
                customer = new { name = "Ana Souza", customerType = "Preferred" },
                items = OrderRequests.SampleItems
            },
            ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
        Assert.Equal("Ana Souza", body.GetProperty("customer").GetProperty("name").GetString());
        Assert.Equal(360m, body.GetProperty("totalAmount").GetDecimal());
    }

    [Fact]
    public async Task Post_WithoutItems_ReturnsBadRequestWithValidationProblem()
    {
        var ct = TestContext.Current.CancellationToken;

        var response = await _client.PostOrderAsync(
            new { customerId = OrderRequests.RegularCustomerId, items = Array.Empty<object>() }, ct);

        await AssertValidationProblemAsync(response, "items", ct);
    }

    [Fact]
    public async Task Post_ZeroQuantity_ReturnsBadRequestNamingTheItem()
    {
        var ct = TestContext.Current.CancellationToken;

        var response = await _client.PostOrderAsync(
            new
            {
                customerId = OrderRequests.RegularCustomerId,
                items = new[] { new { productName = "Industrial Sensor", quantity = 0, unitPrice = 100m } }
            },
            ct);

        await AssertValidationProblemAsync(response, "items[0].quantity", ct);
    }

    [Fact]
    public async Task Post_ZeroUnitPrice_ReturnsBadRequestNamingTheItem()
    {
        var ct = TestContext.Current.CancellationToken;

        var response = await _client.PostOrderAsync(
            new
            {
                customerId = OrderRequests.RegularCustomerId,
                items = new[] { new { productName = "Cable Kit", quantity = 1, unitPrice = 0m } }
            },
            ct);

        await AssertValidationProblemAsync(response, "items[0].unitPrice", ct);
    }

    [Fact]
    public async Task Post_CustomerIdAndCustomerTogether_ReturnsBadRequest()
    {
        var ct = TestContext.Current.CancellationToken;

        var response = await _client.PostOrderAsync(
            new
            {
                customerId = OrderRequests.RegularCustomerId,
                customer = new { name = "Ana Souza", customerType = "Regular" },
                items = OrderRequests.SampleItems
            },
            ct);

        await AssertValidationProblemAsync(response, "customer", ct);
    }

    [Fact]
    public async Task Post_UnknownCustomerId_ReturnsUnprocessableEntity()
    {
        var ct = TestContext.Current.CancellationToken;

        var response = await _client.PostOrderAsync(
            new { customerId = 999, items = OrderRequests.SampleItems }, ct);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    private static async Task AssertValidationProblemAsync(
        HttpResponseMessage response, string field, CancellationToken cancellationToken)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        Assert.True(
            body.GetProperty("errors").TryGetProperty(field, out _),
            $"Expected a validation error for '{field}'.");
    }
}
