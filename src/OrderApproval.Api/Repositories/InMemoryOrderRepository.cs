using System.Collections.Concurrent;
using OrderApproval.Api.Domain;

namespace OrderApproval.Api.Repositories;

public sealed class InMemoryOrderRepository : IOrderRepository
{
    private readonly ConcurrentDictionary<int, Order> _orders = new();
    private int _lastId;

    public int NextId() => Interlocked.Increment(ref _lastId);

    public Task AddAsync(Order order, CancellationToken cancellationToken)
    {
        if (!_orders.TryAdd(order.Id, order))
        {
            throw new InvalidOperationException($"Order {order.Id} already exists.");
        }

        return Task.CompletedTask;
    }

    public Task<Order?> FindByIdAsync(int id, CancellationToken cancellationToken) =>
        Task.FromResult(_orders.GetValueOrDefault(id));

    public Task<IReadOnlyList<Order>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Order>>([.. _orders.Values.OrderBy(order => order.Id)]);
}
