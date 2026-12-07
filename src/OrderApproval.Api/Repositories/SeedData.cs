using OrderApproval.Api.Domain;

namespace OrderApproval.Api.Repositories;

public static class SeedData
{
    public static async Task SeedCustomersAsync(this ICustomerRepository customers, CancellationToken cancellationToken = default)
    {
        await customers.AddAsync(new Customer(customers.NextId(), "John Doe", CustomerType.Regular), cancellationToken);
        await customers.AddAsync(new Customer(customers.NextId(), "Maria Silva", CustomerType.Preferred), cancellationToken);
    }
}
