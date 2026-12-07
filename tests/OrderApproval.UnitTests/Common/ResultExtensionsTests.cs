using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OrderApproval.Api.Common;

namespace OrderApproval.UnitTests.Common;

public class ResultExtensionsTests
{
    private readonly TestController _controller = new();

    [Fact]
    public void ToActionResult_Success_ReturnsSuccessResultWithValue()
    {
        Result<string> result = "Cable Kit";

        var actionResult = result.ToActionResult(_controller, _controller.Ok);

        var ok = Assert.IsType<OkObjectResult>(actionResult);
        Assert.Equal("Cable Kit", ok.Value);
    }

    [Theory]
    [InlineData(ErrorType.Validation, StatusCodes.Status400BadRequest)]
    [InlineData(ErrorType.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(ErrorType.Conflict, StatusCodes.Status409Conflict)]
    [InlineData(ErrorType.Unprocessable, StatusCodes.Status422UnprocessableEntity)]
    [InlineData(ErrorType.BadGateway, StatusCodes.Status502BadGateway)]
    [InlineData(ErrorType.ServiceUnavailable, StatusCodes.Status503ServiceUnavailable)]
    [InlineData(ErrorType.GatewayTimeout, StatusCodes.Status504GatewayTimeout)]
    public void ToActionResult_Failure_ReturnsProblemDetailsWithMatchingStatus(ErrorType errorType, int expectedStatus)
    {
        Result<string> result = new Error(errorType, "Something failed", "It failed for a reason.");

        var actionResult = result.ToActionResult(_controller, _controller.Ok);

        var objectResult = Assert.IsType<ObjectResult>(actionResult);
        var problem = Assert.IsType<ProblemDetails>(objectResult.Value);
        Assert.Equal(expectedStatus, objectResult.StatusCode);
        Assert.Equal(expectedStatus, problem.Status);
        Assert.Equal("Something failed", problem.Title);
        Assert.Equal("It failed for a reason.", problem.Detail);
    }

    private sealed class TestController : ControllerBase;
}
