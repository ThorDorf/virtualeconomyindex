namespace VirtualEconomyIndex.Worker.Scheduling.Running;

/// <summary>One <c>job_state</c> row: the progress of a job that survives a recycle (architecture section 4.1).</summary>
public sealed record JobStateRecord(
    string JobName,
    string? SavedState,
    bool HasPendingWork,
    DateTime? CurrentRunStartedAtUtc,
    DateTime? LastCompletedRunStartedAtUtc,
    DateTime? LastCompletedAtUtc,
    DateTime? LastStepStartedAtUtc,
    DateTime? LastStepFinishedAtUtc,
    int? RemainingCount,
    int ConsecutiveFailureCount,
    string? LastSummary,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc)
{
    /// <summary>The reserved <c>job_name</c> of the row that holds the last call of <c>/jobs/run</c>.</summary>
    public const string JobRunEndpointName = "JobRunEndpoint";

    /// <summary>A row the runner has not saved yet, first seen at <paramref name="createdAtUtc"/>.</summary>
    public static JobStateRecord CreateNew(string jobName, DateTime createdAtUtc)
    {
        return new JobStateRecord(jobName, null, false, null, null, null, null, null, null, 0, null, createdAtUtc, createdAtUtc);
    }

    /// <summary>The part of the row that decides whether the job is due (architecture section 4.1 step 5).</summary>
    public JobProgressSnapshot ToSnapshot()
    {
        return new JobProgressSnapshot(HasPendingWork, LastStepFinishedAtUtc, LastCompletedRunStartedAtUtc, CreatedAtUtc, ConsecutiveFailureCount > 0);
    }
}
