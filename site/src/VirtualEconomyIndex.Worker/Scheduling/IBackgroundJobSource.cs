namespace VirtualEconomyIndex.Worker.Scheduling;

/// <summary>
/// Creates background jobs from data, for example one polling job per connector (architecture section 2.3).
/// Every job it creates follows the rules of <see cref="IBackgroundJob"/>: a step must finish before
/// <see cref="JobStepContext.DeadlineUtc"/>, and a step may be repeated with the same
/// <see cref="JobStepContext.SavedState"/> after a recycle, so every write must be idempotent (decision TECH-4).
/// Register a source from its feature module with
/// <see cref="BackgroundJobServiceCollectionExtensions.AddBackgroundJobSource{TSource}(Microsoft.Extensions.DependencyInjection.IServiceCollection)"/>.
/// </summary>
public interface IBackgroundJobSource
{
    IEnumerable<IBackgroundJob> CreateJobs();
}
