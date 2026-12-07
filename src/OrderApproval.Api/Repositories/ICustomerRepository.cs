using OrderApproval.Api.Domain;

namespace OrderApproval.Api.Repositories;

public interface ICustomerRepository
{
    int NextId();

    Task AddAsync(Customer customer, CancellationToken cancellationToken);

    Task<Customer?> FindByIdAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Customer>> ListAsync(CancellationToken cancellationToken);
}
