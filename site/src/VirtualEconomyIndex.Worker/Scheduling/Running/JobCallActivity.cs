namespace VirtualEconomyIndex.Worker.Scheduling.Running;

/// <summary>
/// What <c>/jobs/run</c> did in this process, for <c>/health</c>. When jobs stop, it tells the causes apart without the
/// database or a sign-in: no call since the start means that the URL cron does not call, calls that find the lock held mean
/// that something keeps it, the running step has a name, and so do the jobs whose last step failed. It lives in memory, so it starts empty with the process.
/// </summary>
public sealed class JobCallActivity(TimeProvider timeProvider)
{
    private readonly Lock gate = new();
    private Snapshot current = new(timeProvider.GetUtcNow().UtcDateTime, null, null, null, null, null, new Dictionary<string, int>());

    public Snapshot Current
    {
        get
        {
            lock (gate)
            {
                return current;
            }
        }
    }

    public void CallArrived() => Change(state => state with { LastCallAtUtc = Now() });

    public void LockWasHeld() => Change(state => state with { LastLockHeldAtUtc = Now() });

    public void StepStarted(string jobName) => Change(state => state with { RunningJob = jobName, RunningSinceUtc = Now() });

    public void StepFinished(string jobName, bool hasFailed) => Change(state =>
    {
        var failingJobs = new Dictionary<string, int>(state.FailingJobs, StringComparer.Ordinal);
        if (hasFailed)
        {
            failingJobs[jobName] = failingJobs.GetValueOrDefault(jobName) + 1;
        }
        else
        {
            failingJobs.Remove(jobName);
        }

        return state with { RunningJob = null, RunningSinceUtc = null, LastStepFinishedAtUtc = Now(), FailingJobs = failingJobs };
    });

    private DateTime Now() => timeProvider.GetUtcNow().UtcDateTime;

    private void Change(Func<Snapshot, Snapshot> change)
    {
        lock (gate)
        {
            current = change(current);
        }
    }

    /// <param name="ProcessStartedAtUtc">When this process started counting.</param>
    /// <param name="LastCallAtUtc">The last call with the right key.</param>
    /// <param name="LastLockHeldAtUtc">The last call that did nothing because another one held the lock.</param>
    /// <param name="LastStepFinishedAtUtc">The last step that ended, failed or not, or was left behind.</param>
    /// <param name="RunningJob">The job whose step runs now.</param>
    /// <param name="RunningSinceUtc">When that step started.</param>
    /// <param name="FailingJobs">The jobs whose last step failed, with the number of failures in a row since the process started.</param>
    public sealed record Snapshot(
        DateTime ProcessStartedAtUtc,
        DateTime? LastCallAtUtc,
        DateTime? LastLockHeldAtUtc,
        DateTime? LastStepFinishedAtUtc,
        string? RunningJob,
        DateTime? RunningSinceUtc,
        IReadOnlyDictionary<string, int> FailingJobs);
}
