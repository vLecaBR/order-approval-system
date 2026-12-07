using OrderApproval.Api.Domain;

namespace OrderApproval.Api.Contracts;

public sealed record CustomerResponse(int Id, string Name, CustomerType CustomerType);
