namespace VirtualEconomyIndex.Worker.Scheduling;

/// <summary>
/// A background job that does one bounded step per call and says whether its run is complete
/// (decision TECH-4, architecture sections 2.3 and 4.1). Nothing runs on a timer: the job runner calls
/// <see cref="RunStepAsync"/> inside a <c>/jobs/run</c> call or once for <c>--run-job &lt;Name&gt;</c>.
/// A step must finish before <see cref="JobStepContext.DeadlineUtc"/>. A step may be repeated with the same
/// <see cref="JobStepContext.SavedState"/> after a recycle, so every write must be idempotent.
/// Register a job from its feature module with
/// <see cref="BackgroundJobServiceCollectionExtensions.AddBackgroundJob{TJob}(Microsoft.Extensions.DependencyInjection.IServiceCollection)"/>.
/// </summary>
public interface IBackgroundJob
{
    /// <summary>The name of the job; its schedule is the configuration section <c>Jobs:&lt;Name&gt;</c>.</summary>
    string Name { get; }

    /// <summary>
    /// Does one bounded step. The step must finish before <see cref="JobStepContext.DeadlineUtc"/>, and it may be
    /// repeated with the same <see cref="JobStepContext.SavedState"/> after a recycle, so every write must be idempotent.
    /// </summary>
    Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken);
}
