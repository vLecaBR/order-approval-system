using OrderApproval.Api.Contracts;

namespace OrderApproval.Api.Services;

public interface ICustomerService
{
    Task<IReadOnlyList<CustomerResponse>> ListAsync(CancellationToken cancellationToken);
}
