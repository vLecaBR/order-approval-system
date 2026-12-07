using System.Collections.Concurrent;
using OrderApproval.Api.Repositories;
using OrderApproval.UnitTests.Domain;

namespace OrderApproval.UnitTests.Repositories;

public class InMemoryOrderRepositoryTests
{
    private readonly InMemoryOrderRepository _repository = new();

    [Fact]
    public void NextId_CalledConcurrently_ReturnsDistinctIds()
    {
        var ids = new ConcurrentBag<int>();

        Parallel.For(0, 1000, _ => ids.Add(_repository.NextId()));

        Assert.Equal(1000, ids.Distinct().Count());
    }

    [Fact]
    public async Task FindByIdAsync_StoredOrder_ReturnsSameInstance()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var order = TestOrders.Empty(id: 5);
        await _repository.AddAsync(order, cancellationToken);

        var found = await _repository.FindByIdAsync(5, cancellationToken);

        Assert.Same(order, found);
    }

    [Fact]
    public async Task FindByIdAsync_UnknownId_ReturnsNull()
    {
        var found = await _repository.FindByIdAsync(999, TestContext.Current.CancellationToken);

        Assert.Null(found);
    }

    [Fact]
    public async Task AddAsync_DuplicateId_Throws()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await _repository.AddAsync(TestOrders.Empty(id: 5), cancellationToken);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _repository.AddAsync(TestOrders.Empty(id: 5), cancellationToken));
    }

    [Fact]
    public async Task ListAsync_OrdersAddedOutOfOrder_ReturnsThemSortedById()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await _repository.AddAsync(TestOrders.Empty(id: 2), cancellationToken);
        await _repository.AddAsync(TestOrders.Empty(id: 1), cancellationToken);

        var orders = await _repository.ListAsync(cancellationToken);

        Assert.Equal([1, 2], orders.Select(order => order.Id));
    }
}
