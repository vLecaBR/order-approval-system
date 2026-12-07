using System.Collections.Concurrent;

namespace OrderApproval.Api.Infrastructure;

public sealed class OrderProcessingLock
{
    private readonly ConcurrentDictionary<int, SemaphoreSlim> _semaphores = new();

    public async Task<IDisposable?> TryAcquireAsync(int orderId, CancellationToken cancellationToken)
    {
        var semaphore = _semaphores.GetOrAdd(orderId, _ => new SemaphoreSlim(1, 1));

        return await semaphore.WaitAsync(0, cancellationToken) ? new Releaser(semaphore) : null;
    }

    private sealed class Releaser(SemaphoreSlim semaphore) : IDisposable
    {
        public void Dispose() => semaphore.Release();
    }
}
