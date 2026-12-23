using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.HourlyRollupJob;

/// <summary>
/// Turns raw observations into hourly rows and archives the hour's reference prices, so history survives the raw
/// retention (architecture section 4.2; data model sections 2.2 and 3). Every run recomputes the hour buckets from the
/// previous successful run's start minus one hour (a late observation is picked up by the next run) to the current hour,
/// then snapshots the reference prices that changed in those hours. A price that changed after the last run of its hour
/// would otherwise be missing, and the daily close with it. A price has only its newest change, so an hour that is already
/// archived stays as it is unless its price was the last one. Every write is an upsert, so a repeated step or run leaves the same rows. Any failure is thrown, so
/// the runner records <c>Failed</c> and the next scheduled run retries.
/// </summary>
public sealed partial class HourlyRollupJob(
    HourlyRollupRecomputer recomputer,
    IHourlyRollupWriter hourlyRollupWriter,
    IOptions<HourlyRollupJobOptions> options,
    TimeProvider timeProvider,
    ILogger<HourlyRollupJob> logger) : IBackgroundJob
{
    public string Name => nameof(HourlyRollupJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var state = context.SavedState is null
            ? StartRun(context)
            : JsonSerializer.Deserialize<HourlyRollupJobState>(context.SavedState)
                ?? throw new InvalidOperationException("The saved state of HourlyRollupJob is empty.");

        var result = await recomputer
            .RecomputeUntilAsync(state.NextHourUtc, state.ToHourUtc, context.DeadlineUtc, cancellationToken)
            .ConfigureAwait(false);
        state = state with
        {
            NextHourUtc = result.NextHourUtc,
            BucketCount = state.BucketCount + result.BucketCount,
            RowCount = state.RowCount + result.RowCount,
        };

        if (!result.IsComplete)
        {
            var remainingBuckets = (int)((state.ToHourUtc - state.NextHourUtc).TotalHours) + 1;
            return JobStepResult.Continue(
                JsonSerializer.Serialize(state),
                result.BucketCount,
                0,
                remainingBuckets,
                string.Create(
                    System.Globalization.CultureInfo.InvariantCulture,
                    $"Recomputed {state.BucketCount} hour buckets so far ({state.RowCount} rollup rows); {remainingBuckets} to go."));
        }

        var referencePriceRowCount = await hourlyRollupWriter
            .SnapshotReferencePricesAsync(state.FromHourUtc, state.ToHourUtc.AddHours(1), cancellationToken)
            .ConfigureAwait(false);
        LogCompleted(logger, state.FromHourUtc, state.ToHourUtc, state.BucketCount, state.RowCount, referencePriceRowCount);
        return JobStepResult.Completed(
            state.BucketCount,
            0,
            string.Create(
                System.Globalization.CultureInfo.InvariantCulture,
                $"Recomputed {state.BucketCount} hour buckets ({state.RowCount} rollup rows) and {referencePriceRowCount} reference price rows."));
    }

    /// <summary>
    /// The range of a new run: from the previous successful run's start minus one hour, floored to the hour (the first run:
    /// from now minus <c>Retention:RawObservationDays</c>), to the current hour. A run that was down for longer than the raw
    /// retention starts at the oldest hour that can still have raw observations.
    /// </summary>
    private HourlyRollupJobState StartRun(JobStepContext context)
    {
        var currentHour = FloorToHour(timeProvider.GetUtcNow().UtcDateTime);
        var oldestHour = FloorToHour(currentHour.AddDays(-options.Value.RawObservationDays));
        var fromHour = context.PreviousSuccessStartedAtUtc is { } previousSuccess
            ? FloorToHour(previousSuccess).AddHours(-1)
            : oldestHour;
        fromHour = fromHour < oldestHour ? oldestHour : fromHour;
        fromHour = fromHour > currentHour ? currentHour : fromHour;
        return new HourlyRollupJobState(fromHour, currentHour, fromHour, 0, 0);
    }

    private static DateTime FloorToHour(DateTime value)
    {
        return new DateTime(value.Ticks - (value.Ticks % TimeSpan.TicksPerHour), DateTimeKind.Utc);
    }

    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Information,
        Message = "Hourly rollup run of {FromHourUtc:u} to {ToHourUtc:u}: {BucketCount} buckets, {RollupRowCount} rollup rows, {ReferencePriceRowCount} reference price rows.")]
    private static partial void LogCompleted(
        ILogger logger,
        DateTime fromHourUtc,
        DateTime toHourUtc,
        int bucketCount,
        int rollupRowCount,
        int referencePriceRowCount);
}
