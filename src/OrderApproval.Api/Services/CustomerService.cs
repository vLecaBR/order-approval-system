using OrderApproval.Api.Contracts;
using OrderApproval.Api.Repositories;

namespace OrderApproval.Api.Services;

public sealed class CustomerService(ICustomerRepository customers) : ICustomerService
{
    public async Task<IReadOnlyList<CustomerResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var all = await customers.ListAsync(cancellationToken);

        return [.. all.Select(customer => new CustomerResponse(customer.Id, customer.Name, customer.CustomerType))];
    }
}
