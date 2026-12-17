namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

/// <summary>A <c>job_runs</c> row kept by <see cref="InMemoryJobRunRecorder"/>.</summary>
public sealed record RecordedJobRun(
    long Identifier,
    string JobName,
    DateTime StartedAtUtc,
    DateTime? FinishedAtUtc,
    string Status,
    int ProcessedCount,
    int FailedCount,
    string? Summary,
    string? ErrorText);
