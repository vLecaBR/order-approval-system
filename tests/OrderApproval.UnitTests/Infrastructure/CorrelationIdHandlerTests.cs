using System.Net;
using Microsoft.AspNetCore.Http;
using OrderApproval.Api.Infrastructure;
using OrderApproval.UnitTests.Integration;

namespace OrderApproval.UnitTests.Infrastructure;

public class CorrelationIdHandlerTests
{
    [Fact]
    public async Task SendAsync_RequestHasCorrelationId_ForwardsItInTheHeader()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Items[CorrelationIdMiddleware.HeaderName] = "demo-order-1";

        var forwarded = await SendThroughHandlerAsync(httpContext);

        Assert.Equal(["demo-order-1"], forwarded.Headers.GetValues(CorrelationIdMiddleware.HeaderName));
    }

    [Fact]
    public async Task SendAsync_OutsideOfARequest_SendsWithoutTheHeader()
    {
        var forwarded = await SendThroughHandlerAsync(httpContext: null);

        Assert.False(forwarded.Headers.Contains(CorrelationIdMiddleware.HeaderName));
    }

    private static async Task<HttpRequestMessage> SendThroughHandlerAsync(HttpContext? httpContext)
    {
        HttpRequestMessage? forwarded = null;
        var inner = new StubHttpMessageHandler((request, _) =>
        {
            forwarded = request;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        });
        var handler = new CorrelationIdHandler(new HttpContextAccessor { HttpContext = httpContext })
        {
            InnerHandler = inner
        };
        using var client = new HttpClient(handler);

        await client.GetAsync("http://node-red.test/evaluate-order", TestContext.Current.CancellationToken);

        return forwarded!;
    }
}
