namespace OrderApproval.Api.Common;

public enum ErrorType
{
    Validation,
    NotFound,
    Conflict,
    Unprocessable,
    BadGateway,
    ServiceUnavailable,
    GatewayTimeout
}
