using System.Net;
using Microsoft.AspNetCore.Http;
using OrderApproval.Api.Common;
using OrderApproval.Api.Domain;
using OrderApproval.Api.Integration;

namespace OrderApproval.IntegrationTests;

public sealed class FakeOrderEvaluationClient : IOrderEvaluationClient
{
    private const int TimeoutSeconds = 5;

    private Result<OrderEvaluation> _result =
        new OrderEvaluation(OrderStatus.Approved, "Amount within auto-approval limit");

    private int _calls;

    public int Calls => _calls;

    public void Returns(OrderStatus decision, string? reason = null) =>
        _result = new OrderEvaluation(decision, reason);

    public void FailsWith(int statusCode) =>
        _result = statusCode switch
        {
            StatusCodes.Status502BadGateway => EvaluationErrors.UnexpectedStatus(HttpStatusCode.InternalServerError),
            StatusCodes.Status503ServiceUnavailable => EvaluationErrors.Unavailable,
            StatusCodes.Status504GatewayTimeout => EvaluationErrors.TimedOut(TimeoutSeconds),
            _ => throw new ArgumentOutOfRangeException(nameof(statusCode), statusCode, "Unsupported failure status.")
        };

    public Task<Result<OrderEvaluation>> EvaluateAsync(int orderId, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _calls);

        return Task.FromResult(_result);
    }
}
