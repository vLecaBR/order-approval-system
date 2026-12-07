using OrderApproval.Api.Integration;

namespace OrderApproval.UnitTests.Integration;

public class NodeRedOptionsTests
{
    [Fact]
    public void Defaults_NotConfigured_PointToLocalNodeRedWithTenSecondTimeout()
    {
        var options = new NodeRedOptions();

        Assert.Equal("http://localhost:1880", options.BaseUrl);
        Assert.Equal("/evaluate-order", options.EvaluatePath);
        Assert.Equal(10, options.TimeoutSeconds);
        Assert.True(options.HasValidBaseUrl);
        Assert.True(options.HasValidEvaluatePath);
        Assert.True(options.HasValidTimeout);
    }

    [Theory]
    [InlineData("http://node-red:1880", true)]
    [InlineData("https://workflow.example.test", true)]
    [InlineData("", false)]
    [InlineData("node-red:1880", false)]
    [InlineData("/evaluate-order", false)]
    [InlineData("ftp://node-red", false)]
    public void HasValidBaseUrl_GivenUrl_AcceptsOnlyAbsoluteHttpUrls(string baseUrl, bool expected)
    {
        var options = new NodeRedOptions { BaseUrl = baseUrl };

        Assert.Equal(expected, options.HasValidBaseUrl);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void HasValidEvaluatePath_BlankPath_IsInvalid(string evaluatePath)
    {
        var options = new NodeRedOptions { EvaluatePath = evaluatePath };

        Assert.False(options.HasValidEvaluatePath);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(0, false)]
    [InlineData(-10, false)]
    public void HasValidTimeout_GivenSeconds_AcceptsOnlyPositiveValues(int timeoutSeconds, bool expected)
    {
        var options = new NodeRedOptions { TimeoutSeconds = timeoutSeconds };

        Assert.Equal(expected, options.HasValidTimeout);
    }
}
