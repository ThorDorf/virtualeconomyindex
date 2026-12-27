using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;

namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJobChanges;

/// <summary>
/// A further step of <see cref="ReferencePriceJob.ReferencePriceJob"/> (ING-031): writes <c>change_percent_24_hours</c>,
/// <c>change_percent_7_days</c>, <c>change_percent_30_days</c> and <c>liquidity_score</c> of <c>reference_prices</c>. The formulas
/// are <see cref="PriceChangeCalculator"/> and <see cref="LiquidityScoreCalculator"/> (rule 10).
/// </summary>
/// <remarks>
/// The job calls the step once per batch. The step handles the batch's variants every time, and all priced variants as well when
/// the last full refresh is older than <c>ReferencePrice:ChangeRefreshMinutes</c>, because changes move with time even when
/// prices do not. A full run covers every variant, so it counts as a full refresh. No 7 day volume history is stored: today's
/// 24 hour figure stands in for the 7 day average (task ING-031 step 4).
/// </remarks>
public sealed partial class ReferencePriceChangeStep(
    IReferencePriceChangeStore store,
    IOptions<ReferencePriceChangesOptions> changesOptions,
    IOptions<ReferencePriceJobOptions> jobOptions,
    PriceConfirmationRule confirmationRule,
    TimeProvider timeProvider,
    ILogger<ReferencePriceChangeStep> logger) : IReferencePriceStep
{
    /// <summary>The position among the steps of <see cref="ReferencePriceJob.ReferencePriceJob"/> (task ING-031 step 1).</summary>
    public const int ExecutionOrder = 100;

    private static readonly TimeSpan HourlyLookBack = TimeSpan.FromHours(24);
    /// <summary>Below every change there can be: a price cannot fall by more than 100 percent.</summary>
    private const decimal NoChange = -101m;

    private const int WeekDays = 7;
    private const int MonthDays = 30;

    public int Order => ExecutionOrder;

    public async Task ExecuteAsync(IReadOnlyCollection<int> recomputedVariantIdentifiers, bool isFullRun, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(recomputedVariantIdentifiers);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var batchSize = jobOptions.Value.BatchSize;
        var (gamesWithNewMethod, gamesWithOldGraphs) = await ReadGamesWithNewMethodAsync(now, cancellationToken).ConfigureAwait(false);
        var handled = await RefreshAsync([.. recomputedVariantIdentifiers], gamesWithNewMethod, gamesWithOldGraphs, now, batchSize, cancellationToken).ConfigureAwait(false);

        var refreshAll = isFullRun;
        if (!refreshAll)
        {
            var lastRefresh = await store.ReadLastFullRefreshAsync(cancellationToken).ConfigureAwait(false);
            refreshAll = lastRefresh is not { } refreshedAt
                || now - refreshedAt >= TimeSpan.FromMinutes(changesOptions.Value.ChangeRefreshMinutes);
            if (refreshAll)
            {
                var after = 0;
                while (true)
                {
                    var page = await store.ReadPricedVariantsAsync(after, batchSize, cancellationToken).ConfigureAwait(false);
                    if (page.Count == 0)
                    {
                        break;
                    }

                    handled += await RefreshAsync(page, gamesWithNewMethod, gamesWithOldGraphs, now, batchSize, cancellationToken).ConfigureAwait(false);
                    after = page[^1];
                }
            }
        }

        if (refreshAll)
        {
            await store.WriteLastFullRefreshAsync(now, cancellationToken).ConfigureAwait(false);
        }

        LogRefreshed(logger, handled, refreshAll);
    }

    /// <summary>The four values of one variant; every input is null when missing, and a variant without a price has null changes and a null score.</summary>
    internal static ReferencePriceChangeRow Calculate(
        int variantIdentifier,
        ReferencePriceCurrentRow? current,
        decimal? hourlyPrice24HoursAgo,
        decimal? dailyClose7DaysAgo,
        decimal? dailyClose30DaysAgo,
        decimal? volumeLast24Hours)
    {
        if (current?.Price is not { } price)
        {
            return new ReferencePriceChangeRow(variantIdentifier, null, null, null, null);
        }

        var changes = PriceChangeCalculator.Calculate(price, hourlyPrice24HoursAgo, dailyClose7DaysAgo, dailyClose30DaysAgo);
        var score = LiquidityScoreCalculator.Calculate(
            volumeLast24Hours,
            current.TotalQuantity,
            current.MarketplaceCount,
            current.SpreadPercent,
            LiquidityScoreRule.Default);
        return new ReferencePriceChangeRow(
            variantIdentifier,
            Storable(changes.Change24Hours?.Percent),
            Storable(changes.Change7Days?.Percent),
            Storable(changes.Change30Days?.Percent),
            checked((byte)score));
    }

    /// <summary>Whether the price of 24 hours ago was already chosen by the method that went live at <paramref name="sinceUtc"/>.</summary>
    internal static bool IsSameMethodForDay(DateTime nowUtc, DateTime sinceUtc, TimeSpan settling) => nowUtc - HourlyLookBack >= sinceUtc + settling;

    /// <summary>The changes of a card without those that one odd sale made.</summary>
    internal static ReferencePriceChangeRow OnlyConfirmed(ReferencePriceChangeRow row, IReadOnlyList<decimal> closes, PriceConfirmationRule rule)
    {
        return row with
        {
            ChangePercent24Hours = Confirmed(row.ChangePercent24Hours),
            ChangePercent7Days = Confirmed(row.ChangePercent7Days),
            ChangePercent30Days = Confirmed(row.ChangePercent30Days),
        };

        decimal? Confirmed(decimal? change) => change is { } percent && rule.IsConfirmed(percent, closes) ? change : null;
    }

    /// <summary>The changes of the row without those above the largest one that is believed.</summary>
    private static ReferencePriceChangeRow UpTo(ReferencePriceChangeRow row, decimal largest)
    {
        return row with
        {
            ChangePercent24Hours = Believed(row.ChangePercent24Hours),
            ChangePercent7Days = Believed(row.ChangePercent7Days),
            ChangePercent30Days = Believed(row.ChangePercent30Days),
        };

        decimal? Believed(decimal? change) => change <= largest ? change : null;
    }

    /// <summary>A change that does not fit the column <c>DECIMAL(9,4)</c> comes from a wrong price, not from the market: it is not shown.</summary>
    private static decimal? Storable(decimal? percent) => percent < 99_999m ? percent : null;

    /// <summary>
    /// The games whose prices of 24 hours ago were not all chosen the way they are now, and those whose graphs of imported prices may
    /// still stand at the level of the earlier prices.
    /// </summary>
    private async Task<(IReadOnlyCollection<string> NewMethod, IReadOnlyCollection<string> OldGraphs)> ReadGamesWithNewMethodAsync(DateTime now, CancellationToken cancellationToken)
    {
        var settling = TimeSpan.FromMinutes(changesOptions.Value.PriceMethodSettlingMinutes);
        var graphsSettling = TimeSpan.FromMinutes(changesOptions.Value.PriceMethodGraphsMinutes);
        var games = new List<string>();
        var gamesWithOldGraphs = new List<string>();
        foreach (var (gameSlug, method) in changesOptions.Value.PriceMethods)
        {
            var since = await store
                .RecordPriceMethodAsync(gameSlug, method.Version, method.SinceUtc?.UtcDateTime ?? now, cancellationToken)
                .ConfigureAwait(false);
            if (!IsSameMethodForDay(now, since, settling))
            {
                games.Add(gameSlug);
            }

            if (now < since + graphsSettling)
            {
                gamesWithOldGraphs.Add(gameSlug);
            }
        }

        return (games, gamesWithOldGraphs);
    }

    private async Task<int> RefreshAsync(
        IReadOnlyList<int> variantIdentifiers,
        IReadOnlyCollection<string> gamesWithNewMethod,
        IReadOnlyCollection<string> gamesWithOldGraphs,
        DateTime now,
        int batchSize,
        CancellationToken cancellationToken)
    {
        var handled = 0;
        for (var offset = 0; offset < variantIdentifiers.Count; offset += batchSize)
        {
            var chunk = variantIdentifiers.Skip(offset).Take(batchSize).ToArray();
            await RefreshChunkAsync(chunk, gamesWithNewMethod, gamesWithOldGraphs, now, cancellationToken).ConfigureAwait(false);
            handled += chunk.Length;
        }

        return handled;
    }

    private async Task RefreshChunkAsync(
        int[] chunk,
        IReadOnlyCollection<string> gamesWithNewMethod,
        IReadOnlyCollection<string> gamesWithOldGraphs,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(now);
        var currentRows = (await store.ReadCurrentRowsAsync(chunk, cancellationToken).ConfigureAwait(false))
            .ToDictionary(row => row.VariantIdentifier);
        var hourly = ToLookup(await store.ReadHourlyPricesAsync(chunk, now - HourlyLookBack, cancellationToken).ConfigureAwait(false));
        var week = ToLookup(await store.ReadDailyClosesAsync(chunk, today.AddDays(-WeekDays), cancellationToken).ConfigureAwait(false));
        var month = ToLookup(await store.ReadDailyClosesAsync(chunk, today.AddDays(-MonthDays), cancellationToken).ConfigureAwait(false));
        var cardCloses = (await store.ReadTradingCardClosesAsync(chunk, today.AddDays(-MonthDays - 1), cancellationToken).ConfigureAwait(false))
            .ToLookup(row => row.VariantIdentifier, row => row.Price);
        var oldestSeenAtUtc = now - TimeSpan.FromMinutes(jobOptions.Value.MaximumAgeMinutes);
        var volumes = (await store.ReadVolumesAsync(chunk, oldestSeenAtUtc, cancellationToken).ConfigureAwait(false))
            .ToDictionary(row => row.VariantIdentifier, row => row.SalesCountLast24Hours);

        foreach (var variant in await store.ReadVariantsOfGamesAsync(chunk, gamesWithNewMethod, cancellationToken).ConfigureAwait(false))
        {
            hourly.Remove(variant);
        }

        foreach (var variant in await store.ReadVariantsOfGamesAsync(chunk, gamesWithOldGraphs, cancellationToken).ConfigureAwait(false))
        {
            week.Remove(variant);
            month.Remove(variant);
        }

        var largestChanges = new Dictionary<int, decimal>();
        foreach (var (gameSlug, rule) in changesOptions.Value.ChangeRules)
        {
            foreach (var (variant, isTradedEnough) in await store.ReadTradedEnoughAsync(chunk, gameSlug, rule, today.AddDays(-MonthDays), cancellationToken).ConfigureAwait(false))
            {
                largestChanges[variant] = isTradedEnough ? rule.MaximumChangePercent : NoChange;
            }
        }

        var rows = new List<ReferencePriceChangeRow>(chunk.Length);
        foreach (var variant in chunk)
        {
            if (!currentRows.TryGetValue(variant, out var current))
            {
                continue;
            }

            var row = Calculate(
                variant,
                current,
                hourly.GetValueOrDefault(variant),
                week.GetValueOrDefault(variant),
                month.GetValueOrDefault(variant),
                volumes.TryGetValue(variant, out var volume) ? volume : null);
            if (largestChanges.TryGetValue(variant, out var largest))
            {
                row = UpTo(row, largest);
            }

            rows.Add(current.Price is { } price && cardCloses.Contains(variant) ? OnlyConfirmed(row, [.. cardCloses[variant], price], confirmationRule) : row);
        }

        await store.UpdateAsync(rows, cancellationToken).ConfigureAwait(false);
    }

    private static Dictionary<int, decimal> ToLookup(IReadOnlyList<ReferencePriceHistoryRow> rows)
    {
        var lookup = new Dictionary<int, decimal>(rows.Count);
        foreach (var row in rows)
        {
            lookup[row.VariantIdentifier] = row.Price;
        }

        return lookup;
    }

    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Information,
        Message = "Reference price changes: {HandledCount} variants refreshed (all priced variants refreshed: {WasFullRefresh}).")]
    private static partial void LogRefreshed(ILogger logger, int handledCount, bool wasFullRefresh);
}
