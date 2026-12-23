using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Worker.Jobs.DailyRollupJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.MarketCapitalisationJob;

/// <summary>
/// Hourly, stores the listed market capitalisation of every game, item class and category (architecture section 4.2; task
/// ING-033). The hourly row has <c>snapshot_at_utc</c> at the start of the current hour and is valued from the current
/// <c>reference_prices</c>. The first run after 00:00 also writes the daily close at 00:00 of today, valued from yesterday's
/// <c>reference_price_daily.close_price</c> after <see cref="DailyRollupRecomputer"/> has recomputed yesterday; an existing daily
/// close is never overwritten. A daily close and the hourly row of hour 00:00 share one primary key, so the daily close is the
/// row of that hour and the job writes no hourly row at 00:00. Games are walked one at a time; a step stops at its deadline and
/// the next call resumes after the last game written. Every write is an upsert, so a repeated step leaves the same rows; a
/// failure is thrown, so the runner records <c>Failed</c> and the next scheduled run retries.
/// </summary>
public sealed partial class MarketCapitalisationJob(
    IMarketCapitalisationStore store,
    DailyRollupRecomputer dailyRollupRecomputer,
    IOptions<MarketCapitalisationJobOptions> options,
    TimeProvider timeProvider,
    ILogger<MarketCapitalisationJob> logger) : IBackgroundJob
{
    public string Name => nameof(MarketCapitalisationJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Value;
        var state = context.SavedState is null
            ? new MarketCapitalisationJobState(StartOfHour(timeProvider.GetUtcNow().UtcDateTime), 0, false, 0, 0, 0)
            : JsonSerializer.Deserialize<MarketCapitalisationJobState>(context.SavedState)
                ?? throw new InvalidOperationException("The saved state of MarketCapitalisationJob is empty.");

        var snapshotAtUtc = DateTime.SpecifyKind(state.SnapshotAtUtc, DateTimeKind.Utc);
        var today = DateOnly.FromDateTime(snapshotAtUtc);
        var midnightUtc = today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var games = await store.ReadGameIdentifiersAsync(settings.MinimumMarketplaces, cancellationToken).ConfigureAwait(false);
        var stepGameCount = 0;
        var stepStartedAtUtc = timeProvider.GetUtcNow().UtcDateTime;

        // The recompute, the daily close and the hourly row each read the days of every variant; together they are too long for one step.
        bool IsHalfOfTheStepUsed()
        {
            var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
            return nowUtc - stepStartedAtUtc > context.DeadlineUtc - nowUtc;
        }

        JobStepResult ContinueLater() => JobStepResult.Continue(
            JsonSerializer.Serialize(state),
            stepGameCount,
            0,
            games.Count(remaining => remaining > state.LastGameIdentifier),
            string.Create(
                CultureInfo.InvariantCulture,
                $"Stored {state.GameCount} games so far ({state.HourlyRowCount} hourly rows, {state.DailyCloseRowCount} daily close rows); more to go."));

        foreach (var game in games.Where(game => game > state.LastGameIdentifier))
        {
            if (stepGameCount > 0 && timeProvider.GetUtcNow().UtcDateTime >= context.DeadlineUtc)
            {
                return ContinueLater();
            }

            var catalogue = await store.ReadCatalogueAsync(game, cancellationToken).ConfigureAwait(false);
            if (!await store.DailyCloseExistsAsync(game, midnightUtc, cancellationToken).ConfigureAwait(false))
            {
                if (!state.RecomputedYesterday)
                {
                    await dailyRollupRecomputer.RecomputeAsync(today.AddDays(-1), today.AddDays(-1), cancellationToken).ConfigureAwait(false);
                    state = state with { RecomputedYesterday = true };
                    if (IsHalfOfTheStepUsed())
                    {
                        return ContinueLater();
                    }
                }

                var dailyCloseRowCount = await WriteDailyCloseAsync(catalogue, today, midnightUtc, settings, cancellationToken).ConfigureAwait(false);
                state = state with { DailyCloseRowCount = state.DailyCloseRowCount + dailyCloseRowCount };
                if (snapshotAtUtc != midnightUtc && IsHalfOfTheStepUsed())
                {
                    return ContinueLater();
                }
            }

            var hourlyRowCount = 0;
            if (snapshotAtUtc != midnightUtc)
            {
                hourlyRowCount = await WriteHourlyAsync(catalogue, today, snapshotAtUtc, settings, cancellationToken).ConfigureAwait(false);
            }

            stepGameCount++;
            state = state with
            {
                LastGameIdentifier = game,
                GameCount = state.GameCount + 1,
                HourlyRowCount = state.HourlyRowCount + hourlyRowCount,
            };
        }

        LogCompleted(logger, snapshotAtUtc, state.GameCount, state.HourlyRowCount, state.DailyCloseRowCount);
        return JobStepResult.Completed(
            stepGameCount,
            0,
            string.Create(
                CultureInfo.InvariantCulture,
                $"Stored {state.GameCount} games at {snapshotAtUtc:yyyy-MM-dd HH:mm}: {state.HourlyRowCount} hourly rows, {state.DailyCloseRowCount} daily close rows."));
    }

    internal static DateTime StartOfHour(DateTime utc)
    {
        return new DateTime(utc.Year, utc.Month, utc.Day, utc.Hour, 0, 0, DateTimeKind.Utc);
    }

    /// <summary>The daily close of today: yesterday's closes and the supply median up to and including yesterday (step 4).</summary>
    private async Task<int> WriteDailyCloseAsync(
        CapitalisationCatalogue catalogue,
        DateOnly today,
        DateTime midnightUtc,
        MarketCapitalisationJobOptions settings,
        CancellationToken cancellationToken)
    {
        var yesterday = today.AddDays(-1);
        var prices = await store.ReadDailyClosesAsync(catalogue.GameIdentifier, yesterday, cancellationToken).ConfigureAwait(false);
        var totals = await store
            .ReadDailyListingTotalsAsync(catalogue.GameIdentifier, yesterday.AddDays(1 - settings.SupplyMedianDays), yesterday, cancellationToken)
            .ConfigureAwait(false);
        var rows = CapitalisationSnapshotBuilder.Build(catalogue, prices, totals, midnightUtc, isDailyClose: true, settings.MinimumMarketplaces);

        // The Game row goes last: its presence is what marks the daily close of a game as complete.
        var ordered = rows.Where(row => row.ScopeType != CapitalisationScopeType.Game).Concat(rows.Where(row => row.ScopeType == CapitalisationScopeType.Game));
        foreach (var batch in ordered.Chunk(settings.BatchSize))
        {
            await store.UpsertDailyCloseAsync(batch, cancellationToken).ConfigureAwait(false);
        }

        return rows.Count;
    }

    /// <summary>The hourly row of the current hour: the current reference prices and the supply median up to and including today (steps 2 and 3).</summary>
    private async Task<int> WriteHourlyAsync(
        CapitalisationCatalogue catalogue,
        DateOnly today,
        DateTime snapshotAtUtc,
        MarketCapitalisationJobOptions settings,
        CancellationToken cancellationToken)
    {
        var prices = await store.ReadCurrentPricesAsync(catalogue.GameIdentifier, cancellationToken).ConfigureAwait(false);
        var totals = await store
            .ReadDailyListingTotalsAsync(catalogue.GameIdentifier, today.AddDays(1 - settings.SupplyMedianDays), today, cancellationToken)
            .ConfigureAwait(false);
        var rows = CapitalisationSnapshotBuilder.Build(catalogue, prices, totals, snapshotAtUtc, isDailyClose: false, settings.MinimumMarketplaces);
        foreach (var batch in rows.Chunk(settings.BatchSize))
        {
            await store.UpsertHourlyAsync(batch, cancellationToken).ConfigureAwait(false);
        }

        return rows.Count;
    }

    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Information,
        Message = "Market capitalisation run of {SnapshotAtUtc:yyyy-MM-dd HH:mm}: {GameCount} games, {HourlyRowCount} hourly rows, {DailyCloseRowCount} daily close rows.")]
    private static partial void LogCompleted(ILogger logger, DateTime snapshotAtUtc, int gameCount, int hourlyRowCount, int dailyCloseRowCount);
}
