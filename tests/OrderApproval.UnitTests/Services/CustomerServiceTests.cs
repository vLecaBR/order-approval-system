using OrderApproval.Api.Contracts;
using OrderApproval.Api.Domain;
using OrderApproval.Api.Repositories;
using OrderApproval.Api.Services;

namespace OrderApproval.UnitTests.Services;

public class CustomerServiceTests
{
    [Fact]
    public async Task ListAsync_SeededRepository_ReturnsOneRegularAndOnePreferredCustomer()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var repository = new InMemoryCustomerRepository();
        await repository.SeedCustomersAsync(cancellationToken);
        var service = new CustomerService(repository);

        var customers = await service.ListAsync(cancellationToken);

        Assert.Equal(
            [
                new CustomerResponse(1, "John Doe", CustomerType.Regular),
                new CustomerResponse(2, "Maria Silva", CustomerType.Preferred)
            ],
            customers);
    }
}
