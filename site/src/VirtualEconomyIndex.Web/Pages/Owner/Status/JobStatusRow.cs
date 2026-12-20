namespace VirtualEconomyIndex.Web.Pages.Owner.Status;

/// <summary>One job: its newest <c>job_runs</c> row and its <c>job_state</c> row. The run fields are null when the job has no run row.</summary>
public sealed record JobStatusRow(
    string JobName,
    DateTime? LastStepStartedAtUtc,
    DateTime? LastStepFinishedAtUtc,
    string? LastStepStatus,
    int? LastStepProcessedCount,
    int? LastStepFailedCount,
    string? LastStepSummary,
    DateTime? LastCompletedAtUtc,
    bool HasPendingWork,
    DateTime? CurrentRunStartedAtUtc,
    int? RemainingCount,
    int ConsecutiveFailureCount);
