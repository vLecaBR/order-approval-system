using System.Collections.Concurrent;
using OrderApproval.Api.Domain;

namespace OrderApproval.Api.Repositories;

public sealed class InMemoryCustomerRepository : ICustomerRepository
{
    private readonly ConcurrentDictionary<int, Customer> _customers = new();
    private int _lastId;

    public int NextId() => Interlocked.Increment(ref _lastId);

    public Task AddAsync(Customer customer, CancellationToken cancellationToken)
    {
        if (!_customers.TryAdd(customer.Id, customer))
        {
            throw new InvalidOperationException($"Customer {customer.Id} already exists.");
        }

        return Task.CompletedTask;
    }

    public Task<Customer?> FindByIdAsync(int id, CancellationToken cancellationToken) =>
        Task.FromResult(_customers.GetValueOrDefault(id));

    public Task<IReadOnlyList<Customer>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Customer>>([.. _customers.Values.OrderBy(customer => customer.Id)]);
}
