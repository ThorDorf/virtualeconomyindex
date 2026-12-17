namespace VirtualEconomyIndex.Worker.Scheduling.Running;

/// <summary>The end of one <c>job_runs</c> row.</summary>
/// <param name="Identifier">The row returned by <see cref="IJobRunRecorder.StartAsync"/>.</param>
/// <param name="Status"><see cref="JobRunStatusNames.Succeeded"/> or <see cref="JobRunStatusNames.Failed"/>.</param>
/// <param name="FinishedAtUtc">When the step ended.</param>
/// <param name="ProcessedCount">Units of work processed.</param>
/// <param name="FailedCount">Units of work that failed.</param>
/// <param name="Summary">The step summary, or the exception message of a failed step.</param>
/// <param name="ErrorText">The exception of a failed step; null on success.</param>
public sealed record JobRunCompletion(
    long Identifier,
    string Status,
    DateTime FinishedAtUtc,
    int ProcessedCount,
    int FailedCount,
    string? Summary,
    string? ErrorText);
