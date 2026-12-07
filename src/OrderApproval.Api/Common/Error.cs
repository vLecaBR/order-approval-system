namespace OrderApproval.Api.Common;

public sealed record Error(ErrorType Type, string Title, string Detail);
