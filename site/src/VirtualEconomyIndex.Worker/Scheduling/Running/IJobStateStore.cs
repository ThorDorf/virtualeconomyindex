namespace VirtualEconomyIndex.Worker.Scheduling.Running;

/// <summary>
/// Reads and writes the <c>job_state</c> row of each job (architecture section 4.1). Every method throws
/// <see cref="JobTableMissingException"/> when the table does not exist.
/// </summary>
public interface IJobStateStore
{
    Task<IReadOnlyList<JobStateRecord>> GetAllAsync(CancellationToken cancellationToken);

    /// <summary>Inserts the row of <paramref name="jobName"/> with <c>created_at_utc</c> = <paramref name="nowUtc"/> when it is absent, and returns the row.</summary>
    Task<JobStateRecord> EnsureAsync(string jobName, DateTime nowUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Saves a successful step: the new saved state, pending work, remaining count and step times, the failure count
    /// reset to 0 and, when the run is complete, the completed-run times with the saved state cleared. Returns the row.
    /// </summary>
    Task<JobStateRecord> SaveSuccessfulStepAsync(JobSuccessfulStep successfulStep, CancellationToken cancellationToken);

    /// <summary>
    /// Saves a failed step: the step times and summary, the failure count up by one, the saved state unchanged.
    /// Returns the row.
    /// </summary>
    Task<JobStateRecord> SaveFailedStepAsync(string jobName, DateTime stepStartedAtUtc, DateTime stepFinishedAtUtc, string summary, CancellationToken cancellationToken);

    /// <summary>Writes the <see cref="JobStateRecord.JobRunEndpointName"/> row: the time of the call, its end and its summary.</summary>
    Task SaveEndpointCallAsync(DateTime callStartedAtUtc, DateTime callFinishedAtUtc, string summary, CancellationToken cancellationToken);
}
