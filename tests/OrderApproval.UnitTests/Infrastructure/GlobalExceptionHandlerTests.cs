using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using OrderApproval.Api.Infrastructure;

namespace OrderApproval.UnitTests.Infrastructure;

public class GlobalExceptionHandlerTests
{
    [Fact]
    public async Task TryHandleAsync_UnexpectedException_WritesGenericProblemDetails()
    {
        var problemDetailsService = new CapturingProblemDetailsService();
        var handler = new GlobalExceptionHandler(problemDetailsService, NullLogger<GlobalExceptionHandler>.Instance);
        var httpContext = new DefaultHttpContext();

        var handled = await handler.TryHandleAsync(
            httpContext,
            new InvalidOperationException("connection string leaked"),
            TestContext.Current.CancellationToken);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status500InternalServerError, httpContext.Response.StatusCode);
        var problem = Assert.Single(problemDetailsService.Written).ProblemDetails;
        Assert.Equal(StatusCodes.Status500InternalServerError, problem.Status);
        Assert.Equal("Unexpected error", problem.Title);
        Assert.DoesNotContain("connection string leaked", problem.Detail);
        Assert.Empty(problem.Extensions);
    }

    private sealed class CapturingProblemDetailsService : IProblemDetailsService
    {
        public List<ProblemDetailsContext> Written { get; } = [];

        public ValueTask WriteAsync(ProblemDetailsContext context)
        {
            Written.Add(context);
            return ValueTask.CompletedTask;
        }

        public ValueTask<bool> TryWriteAsync(ProblemDetailsContext context)
        {
            Written.Add(context);
            return ValueTask.FromResult(true);
        }
    }
}
