using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.HourlyRollupJob;

/// <summary>
/// Turns raw observations into hourly rows and archives the hour's reference prices, so history survives the raw
/// retention (architecture section 4.2; data model sections 2.2 and 3). Every run recomputes the hour buckets from the
/// previous successful run's start minus one hour (a late observation is picked up by the next run) to the current hour.
/// Before that it snapshots the reference prices that changed in those hours: observations wait for days, but a reference
/// price that changes again is lost. Both go through the variants in ranges, and a step stops between two of them. A price that changed after the last run of its hour
/// would otherwise be missing, and the daily close with it. A price has only its newest change, so an hour that is already
/// archived stays as it is unless its price was the last one. Every write is an upsert, so a repeated step or run leaves the same rows. Any failure is thrown, so
/// the runner records <c>Failed</c> and the next scheduled run retries.
/// </summary>
public sealed partial class HourlyRollupJob(
    HourlyRollupRecomputer recomputer,
    IHourlyRollupWriter hourlyRollupWriter,
    IOptions<HourlyRollupJobOptions> options,
    IOptions<HourlyRollupOptions> rollupOptions,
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

        state = await SnapshotReferencePricesAsync(state, context.DeadlineUtc, cancellationToken).ConfigureAwait(false);
        if (state.NextReferenceVariant is not null || timeProvider.GetUtcNow().UtcDateTime >= context.DeadlineUtc)
        {
            return JobStepResult.Continue(
                JsonSerializer.Serialize(state),
                0,
                0,
                RemainingBuckets(state),
                string.Create(CultureInfo.InvariantCulture, $"Archived {state.ReferencePriceRowCount} reference price rows so far; {RemainingBuckets(state)} hour buckets to go."));
        }

        var result = await recomputer
            .RecomputeUntilAsync(state.NextHourUtc, state.ToHourUtc, state.NextVariant, context.DeadlineUtc, cancellationToken)
            .ConfigureAwait(false);
        state = state with
        {
            NextHourUtc = result.NextHourUtc,
            NextVariant = result.NextVariant,
            BucketCount = state.BucketCount + result.BucketCount,
            RowCount = state.RowCount + result.RowCount,
        };

        if (!result.IsComplete)
        {
            return JobStepResult.Continue(
                JsonSerializer.Serialize(state),
                result.BucketCount,
                0,
                RemainingBuckets(state),
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Recomputed {state.BucketCount} hour buckets so far ({state.RowCount} rollup rows); {RemainingBuckets(state)} to go."));
        }

        LogCompleted(logger, state.FromHourUtc, state.ToHourUtc, state.BucketCount, state.RowCount, state.ReferencePriceRowCount);
        return JobStepResult.Completed(
            state.BucketCount,
            0,
            string.Create(
                CultureInfo.InvariantCulture,
                $"Recomputed {state.BucketCount} hour buckets ({state.RowCount} rollup rows) and {state.ReferencePriceRowCount} reference price rows."));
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

    /// <summary>Archives the reference prices that changed in the hours of the run, at least one range of variants per call.</summary>
    private async Task<HourlyRollupJobState> SnapshotReferencePricesAsync(HourlyRollupJobState state, DateTime deadlineUtc, CancellationToken cancellationToken)
    {
        if (state.NextReferenceVariant is not { } variant)
        {
            return state;
        }

        var variantsPerStatement = rollupOptions.Value.VariantsPerStatement;
        var lastVariant = await hourlyRollupWriter.ReadLastVariantAsync(cancellationToken).ConfigureAwait(false);
        var rowCount = state.ReferencePriceRowCount;
        do
        {
            rowCount += await hourlyRollupWriter
                .SnapshotReferencePricesAsync(state.FromHourUtc, state.ToHourUtc.AddHours(1), variant, variant + variantsPerStatement - 1, cancellationToken)
                .ConfigureAwait(false);
            variant += variantsPerStatement;
        }
        while (variant <= lastVariant && timeProvider.GetUtcNow().UtcDateTime < deadlineUtc);

        return state with { NextReferenceVariant = variant > lastVariant ? null : variant, ReferencePriceRowCount = rowCount };
    }

    private static int RemainingBuckets(HourlyRollupJobState state) => (int)(state.ToHourUtc - state.NextHourUtc).TotalHours + 1;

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
