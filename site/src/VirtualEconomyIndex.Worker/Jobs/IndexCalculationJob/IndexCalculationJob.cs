using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob;

/// <summary>
/// Every hour (PROD-3; <c>Jobs:IndexCalculationJob:IntervalSeconds</c>) gives every <c>Live</c> index its indicative value through
/// <see cref="IIndexCalculationRunner"/> (architecture section 4.2). The few indexes fit in one step. The runner upserts by
/// <c>(index, granularity, period_start_utc)</c>, so a repeated step or a second run in the same hour overwrites that hour's
/// row; a failure is thrown, so the runner records <c>Failed</c> and the next call retries. Logs value and coverage per index.
/// </summary>
public sealed partial class IndexCalculationJob(
    IIndexCalculationRunner runner,
    TimeProvider timeProvider,
    ILogger<IndexCalculationJob> logger) : IBackgroundJob
{
    public string Name => nameof(IndexCalculationJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var summary = await runner.CalculateAsync(timeProvider.GetUtcNow().UtcDateTime, cancellationToken).ConfigureAwait(false);
        LogCompleted(logger, summary.PeriodStartUtc, summary.PublishedCount, summary.NotPublishedCount, summary.SkippedCount);
        return JobStepResult.Completed(summary.PublishedCount, 0, summary.Describe());
    }

    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Information,
        Message = "Index calculation of the hour {PeriodStartUtc:yyyy-MM-dd HH:mm}: {PublishedCount} published, {NotPublishedCount} not published, {SkippedCount} skipped.")]
    private static partial void LogCompleted(ILogger logger, DateTime periodStartUtc, int publishedCount, int notPublishedCount, int skippedCount);
}
