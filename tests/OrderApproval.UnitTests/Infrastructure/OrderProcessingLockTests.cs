using OrderApproval.Api.Infrastructure;

namespace OrderApproval.UnitTests.Infrastructure;

public class OrderProcessingLockTests
{
    private readonly OrderProcessingLock _lock = new();

    [Fact]
    public async Task TryAcquireAsync_OrderAlreadyLocked_ReturnsNullWithoutWaiting()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var held = await _lock.TryAcquireAsync(1, cancellationToken);

        var second = await _lock.TryAcquireAsync(1, cancellationToken);

        Assert.NotNull(held);
        Assert.Null(second);
    }

    [Fact]
    public async Task TryAcquireAsync_AfterRelease_CanBeAcquiredAgain()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var held = await _lock.TryAcquireAsync(1, cancellationToken);
        held!.Dispose();

        using var again = await _lock.TryAcquireAsync(1, cancellationToken);

        Assert.NotNull(again);
    }

    [Fact]
    public async Task TryAcquireAsync_DifferentOrders_DoNotBlockEachOther()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var first = await _lock.TryAcquireAsync(1, cancellationToken);

        using var second = await _lock.TryAcquireAsync(2, cancellationToken);

        Assert.NotNull(first);
        Assert.NotNull(second);
    }

    [Fact]
    public async Task TryAcquireAsync_ManyConcurrentRequestsForOneOrder_GrantsOnlyOne()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var attempts = await Task.WhenAll(
            Enumerable.Range(0, 100).Select(_ => Task.Run(() => _lock.TryAcquireAsync(1, cancellationToken))));

        Assert.Single(attempts, handle => handle is not null);
    }
}
