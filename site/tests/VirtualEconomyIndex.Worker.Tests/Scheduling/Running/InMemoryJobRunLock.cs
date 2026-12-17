using VirtualEconomyIndex.Worker.Scheduling.Running;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

/// <summary>An <see cref="IJobRunLock"/> in memory; <see cref="IsHeldElsewhere"/> plays another call that holds it.</summary>
public sealed class InMemoryJobRunLock : IJobRunLock
{
    private int held;

    public bool IsHeldElsewhere { get; set; }

    public int AcquiredCount { get; private set; }

    public bool IsHeld => Volatile.Read(ref held) == 1;

    public Task<IAsyncDisposable?> TryAcquireAsync(CancellationToken cancellationToken)
    {
        if (IsHeldElsewhere || Interlocked.CompareExchange(ref held, 1, 0) == 1)
        {
            return Task.FromResult<IAsyncDisposable?>(null);
        }

        AcquiredCount++;
        return Task.FromResult<IAsyncDisposable?>(new Lease(this));
    }

    private sealed class Lease(InMemoryJobRunLock owner) : IAsyncDisposable
    {
        public ValueTask DisposeAsync()
        {
            Volatile.Write(ref owner.held, 0);
            return ValueTask.CompletedTask;
        }
    }
}
