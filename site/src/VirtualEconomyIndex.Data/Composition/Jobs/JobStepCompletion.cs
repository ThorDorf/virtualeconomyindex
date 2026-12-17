namespace VirtualEconomyIndex.Data.Composition.Jobs;

/// <summary>
/// What the job runner tells every <see cref="IJobStepCompletedHandler"/> (architecture section 4.1 step 6).
/// Register handlers from the feature's own module. Never add to a central list.
/// </summary>
/// <param name="JobName">The job whose step ended; null for the call that ends a <c>/jobs/run</c> call.</param>
/// <param name="Status">The <c>job_runs</c> status of the step (<c>Succeeded</c> or <c>Failed</c>); null for the call that ends a <c>/jobs/run</c> call.</param>
/// <param name="CompletedAtUtc">When the step or the call ended.</param>
public sealed record JobStepCompletion(string? JobName, string? Status, DateTime CompletedAtUtc);
