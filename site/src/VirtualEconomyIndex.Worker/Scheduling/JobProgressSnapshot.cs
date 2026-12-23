namespace VirtualEconomyIndex.Worker.Scheduling;

/// <summary>
/// The progress of one job that decides whether it is due (architecture section 4.1 step 5). The job runner fills it
/// from the job's <c>job_state</c> row.
/// </summary>
/// <param name="HasPendingWork"><c>has_pending_work</c>: the last successful step did not complete its run.</param>
/// <param name="LastStepFinishedAtUtc"><c>last_step_finished_at_utc</c>: when the last step ended, whatever its result.</param>
/// <param name="LastCompletedRunStartedAtUtc"><c>last_completed_run_started_at_utc</c>: when the first step of the last completed run started.</param>
/// <param name="FirstSeenAtUtc"><c>created_at_utc</c>: when the runner first saw the job.</param>
/// <param name="HasFailed"><c>consecutive_failure_count</c> above zero: the last step failed.</param>
public sealed record JobProgressSnapshot(
    bool HasPendingWork,
    DateTime? LastStepFinishedAtUtc,
    DateTime? LastCompletedRunStartedAtUtc,
    DateTime FirstSeenAtUtc,
    bool HasFailed = false);
