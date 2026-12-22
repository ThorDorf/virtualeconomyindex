using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;

/// <summary>
/// Every <c>Jobs:IndexDailyCloseJob:IntervalSeconds</c> (30 minutes) from <c>RetryFromUtc</c> (00:10) to <c>RetryUntilUtc</c> (06:00)
/// closes yesterday for every index through <see cref="IndexDailyCloseCalculator"/> (task ING-036), until every index has a final
/// close of yesterday; a provisional or unpublished close is so retried during the morning. For the rest of the day it still closes
/// yesterday when an index has no close of it at all, for example because the site was down during the morning. A failure is logged at <c>Critical</c> and thrown, so the runner records
/// <c>Failed</c>, <c>/owner/status/</c> shows it and the next <c>/jobs/run</c> call retries; the owner can rerun at once with
/// <c>/jobs/run?key=…&amp;job=IndexDailyCloseJob</c>. Every write is idempotent: a final close is never changed and a rebalance
/// that already happened inserts nothing.
/// </summary>
public sealed class IndexDailyCloseJob(
    IndexDailyCloseCalculator calculator,
    IOptions<IndexDailyCloseWindowOptions> windowOptions,
    TimeProvider timeProvider) : IBackgroundJob
{
    public string Name => nameof(IndexDailyCloseJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var day = DateOnly.FromDateTime(now).AddDays(-1);
        var window = windowOptions.Value;
        var timeOfDay = TimeOnly.FromDateTime(now);
        if (timeOfDay < window.RetryFromUtc
            || (timeOfDay > window.RetryUntilUtc && await calculator.HasEveryCloseAsync(day, cancellationToken).ConfigureAwait(false)))
        {
            return JobStepResult.Completed(0, 0, string.Create(
                CultureInfo.InvariantCulture,
                $"Outside the close window {window.RetryFromUtc:HH:mm} to {window.RetryUntilUtc:HH:mm} UTC."));
        }

        if (await calculator.IsDayFinalAsync(day, cancellationToken).ConfigureAwait(false))
        {
            return JobStepResult.Completed(0, 0, string.Create(CultureInfo.InvariantCulture, $"Every index has a final close of {day:yyyy-MM-dd}."));
        }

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
