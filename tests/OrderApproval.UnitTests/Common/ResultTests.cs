using OrderApproval.Api.Common;

namespace OrderApproval.UnitTests.Common;

public class ResultTests
{
    private static readonly Error NotFound = new(ErrorType.NotFound, "Order not found", "Order 9 was not found.");

    [Fact]
    public void ImplicitConversion_FromValue_CreatesSuccessWithValue()
    {
        Result<string> result = "Cable Kit";

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.Equal("Cable Kit", result.Value);
    }

    [Fact]
    public void ImplicitConversion_FromError_CreatesFailureWithError()
    {
        Result<string> result = NotFound;

        Assert.False(result.IsSuccess);
        Assert.Equal(NotFound, result.Error);
    }

    [Fact]
    public void Value_FailedResult_Throws()
    {
        Result<string> result = NotFound;

        Assert.Throws<InvalidOperationException>(() => result.Value);
    }
}
