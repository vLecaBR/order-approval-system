using System.Net;
using OrderApproval.Api.Common;

namespace OrderApproval.Api.Integration;

public static class EvaluationErrors
{
    public static readonly Error Unavailable = new(
        ErrorType.ServiceUnavailable,
        "Order evaluation unavailable",
        "The order evaluation service could not be reached.");

    public static readonly Error InvalidBody = InvalidResponse(
        "The order evaluation service returned a body that is not the expected JSON.");

    public static readonly Error UnknownDecision = InvalidResponse(
        "The order evaluation service returned an unknown decision.");

    public static Error TimedOut(int timeoutSeconds) => new(
        ErrorType.GatewayTimeout,
        "Order evaluation timed out",
        $"The order evaluation service did not respond within {timeoutSeconds} seconds.");

    public static Error UnexpectedStatus(HttpStatusCode statusCode) => new(
        ErrorType.BadGateway,
        "Order evaluation failed",
        $"The order evaluation service responded with status {(int)statusCode}.");

    public static Error OrderMismatch(int requestedOrderId, int? returnedOrderId) => InvalidResponse(
        $"The order evaluation service answered for order {returnedOrderId?.ToString() ?? "(none)"} instead of order {requestedOrderId}.");

    private static Error InvalidResponse(string detail) =>
        new(ErrorType.BadGateway, "Invalid order evaluation response", detail);
}
