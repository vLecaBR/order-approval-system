using Microsoft.AspNetCore.Mvc.Testing;

namespace OrderApproval.IntegrationTests;

public class CorrelationIdTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const string HeaderName = "X-Correlation-Id";

    [Fact]
    public async Task AnyRequest_WithCorrelationId_EchoesItInTheResponse()
    {
        var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Add(HeaderName, "demo-order-1");

        var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(["demo-order-1"], response.Headers.GetValues(HeaderName));
    }

    [Fact]
    public async Task AnyRequest_WithoutCorrelationId_GeneratesOne()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);

        var correlationId = Assert.Single(response.Headers.GetValues(HeaderName));
        Assert.True(Guid.TryParseExact(correlationId, "N", out _));
    }

    [Fact]
    public async Task AnyRequest_WithOversizedCorrelationId_ReplacesIt()
    {
        var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Add(HeaderName, new string('x', 65));

        var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        var correlationId = Assert.Single(response.Headers.GetValues(HeaderName));
        Assert.True(Guid.TryParseExact(correlationId, "N", out _));
    }
}
