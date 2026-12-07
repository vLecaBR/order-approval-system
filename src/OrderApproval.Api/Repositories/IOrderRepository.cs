using OrderApproval.Api.Domain;

namespace OrderApproval.Api.Repositories;

public interface IOrderRepository
{
    int NextId();

    Task AddAsync(Order order, CancellationToken cancellationToken);

    Task<Order?> FindByIdAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Order>> ListAsync(CancellationToken cancellationToken);
}
