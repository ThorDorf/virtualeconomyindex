namespace VirtualEconomyIndex.Worker.Scheduling.Running;

/// <summary>
/// Writes one <c>job_runs</c> row per job step (data model section 2.6, architecture section 4.1). Every method throws
/// <see cref="JobTableMissingException"/> when the table does not exist.
/// </summary>
public interface IJobRunRecorder
{
    /// <summary>Inserts a <c>Running</c> row and returns its identifier.</summary>
    Task<long> StartAsync(string jobName, DateTime startedAtUtc, CancellationToken cancellationToken);

    /// <summary>Ends the row with <see cref="JobRunStatusNames.Succeeded"/> or <see cref="JobRunStatusNames.Failed"/>.</summary>
    Task CompleteAsync(JobRunCompletion completion, CancellationToken cancellationToken);

    /// <summary>Inserts a <see cref="JobRunStatusNames.Skipped"/> row and returns its identifier.</summary>
    Task<long> RecordSkippedAsync(string jobName, DateTime skippedAtUtc, string summary, CancellationToken cancellationToken);

    /// <summary>
    /// Sets every <c>Running</c> row that started before <paramref name="startedBeforeUtc"/> to <c>Failed</c> with
    /// <see cref="MySqlJobRunRecorder.AbandonedErrorText"/> and returns those rows.
    /// </summary>
    Task<IReadOnlyList<AbandonedJobRun>> MarkAbandonedAsync(DateTime startedBeforeUtc, CancellationToken cancellationToken);
}
