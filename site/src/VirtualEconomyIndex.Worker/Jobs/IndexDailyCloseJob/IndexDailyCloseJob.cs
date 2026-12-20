using System.Globalization;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;

/// <summary>
/// Daily at <c>Jobs:IndexDailyCloseJob:DailyAtUtc</c> (00:10) closes yesterday for every index through
/// <see cref="IndexDailyCloseCalculator"/> (task ING-036). A failure is logged at <c>Critical</c> and thrown, so the runner records
/// <c>Failed</c>, <c>/owner/status/</c> shows it and the next <c>/jobs/run</c> call retries; the owner can rerun at once with
/// <c>/jobs/run?key=…&amp;job=IndexDailyCloseJob</c>. Every write is idempotent: a final close is never changed and a rebalance
/// that already happened inserts nothing.
/// </summary>
public sealed class IndexDailyCloseJob(IndexDailyCloseCalculator calculator, TimeProvider timeProvider) : IBackgroundJob
{
    public string Name => nameof(IndexDailyCloseJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var day = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime).AddDays(-1);
        var results = await calculator.CloseAllAsync(day, cancellationToken).ConfigureAwait(false);
        var summary = string.Join(
            "; ",
            results.Select(result => string.Create(
                CultureInfo.InvariantCulture,
                $"{result.Slug} {result.Outcome}{(result.Close is { } close ? $" {close}" : string.Empty)}{(result.ChangePercent is { } change ? $" ({change}%)" : string.Empty)}")));
        return JobStepResult.Completed(
            results.Count(result => result.Close is not null),
            0,
            string.Create(CultureInfo.InvariantCulture, $"Index closes of {day:yyyy-MM-dd}: {(summary.Length == 0 ? "no indexes" : summary)}"));
    }
}
