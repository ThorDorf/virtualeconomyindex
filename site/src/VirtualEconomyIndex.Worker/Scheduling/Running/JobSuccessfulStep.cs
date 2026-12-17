namespace VirtualEconomyIndex.Worker.Scheduling.Running;

/// <summary>What the runner saves in <c>job_state</c> after a successful step (architecture section 4.1 step 6).</summary>
/// <param name="JobName">The job.</param>
/// <param name="RunStartedAtUtc">Start of the first step of the run this step belongs to.</param>
/// <param name="StepStartedAtUtc">Start of this step.</param>
/// <param name="StepFinishedAtUtc">End of this step.</param>
/// <param name="Result">What the step returned. When it is complete the completed-run times are set and the saved state cleared.</param>
public sealed record JobSuccessfulStep(
    string JobName,
    DateTime RunStartedAtUtc,
    DateTime StepStartedAtUtc,
    DateTime StepFinishedAtUtc,
    JobStepResult Result);
