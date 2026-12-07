using OrderApproval.Api.Domain;

namespace OrderApproval.Api.Integration;

public sealed record OrderEvaluation(OrderStatus Decision, string? Reason);
