namespace VirtualEconomyIndex.Worker.Scheduling.Running;

/// <summary>
/// The lock that makes one <c>/jobs/run</c> call or <c>--run-job</c> run at a time (architecture section 4.1 step 3).
/// </summary>
public interface IJobRunLock
{
    /// <summary>
    /// Takes the lock without waiting. Returns null when another call holds it. Disposing the returned lease releases the
    /// lock and closes its connection.
    /// </summary>
    Task<IAsyncDisposable?> TryAcquireAsync(CancellationToken cancellationToken);
}
