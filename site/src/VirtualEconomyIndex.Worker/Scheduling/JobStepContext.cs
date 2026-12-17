namespace VirtualEconomyIndex.Worker.Scheduling;

/// <summary>
/// What the job runner tells a job about the step it is asked to do (architecture section 2.3).
/// A step must finish before <see cref="DeadlineUtc"/>. A step may be repeated with the same
/// <see cref="SavedState"/> after a recycle, so every write must be idempotent (decision TECH-4).
/// </summary>
/// <param name="JobRunIdentifier">The <c>job_runs</c> row of this step.</param>
/// <param name="StepStartedAtUtc">When this step started.</param>
/// <param name="DeadlineUtc">Finish the step before this time.</param>
/// <param name="RunStartedAtUtc">Start of the first step of the current run.</param>
/// <param name="PreviousSuccessStartedAtUtc">Start of the first step of the last completed run.</param>
/// <param name="SavedState">What the previous step returned; null at the start of a run.</param>
public sealed record JobStepContext(
    long JobRunIdentifier,
    DateTime StepStartedAtUtc,
    DateTime DeadlineUtc,
    DateTime RunStartedAtUtc,
    DateTime? PreviousSuccessStartedAtUtc,
    string? SavedState);
