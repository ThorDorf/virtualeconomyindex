using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob.Evidence;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;

/// <summary>
/// Every 5 minutes (PROD-3) gives each variant its neutral reference price from <c>marketplace_listing_summaries</c>
/// (architecture sections 3.4 and 4.2; task ING-030). A run recomputes the variants whose summaries changed or were seen since
/// the previous successful run's start minus 60 seconds; the first run, and the first run in each new window of
/// <c>ReferencePrice:FullRecalculationMinutes</c>, recomputes every variant with a summary, which is what notices a price going
/// stale. Variants are walked in key order in batches of <c>ReferencePrice:BatchSize</c>; a step stops at its deadline and the
/// next call resumes after the last variant written. The formulas are calls of <see cref="ReferencePriceCalculator"/> and
/// <see cref="SpreadCalculator"/> (rule 10); <see cref="PriceEvidenceFilter"/> then leaves out prices without evidence. After each batch's write the registered <see cref="IReferencePriceStep"/>s run.
/// The last step writes the cache invalidation events of the run. Every write is an upsert, so a repeated step leaves the same
/// rows; a failure is thrown, so the runner records <c>Failed</c> and the next call retries.
/// </summary>
public sealed partial class ReferencePriceJob : IBackgroundJob
{
    /// <summary>What the price columns hold. Some items cost less than a hundredth of a game's currency, and a price of 0.00 is none.</summary>
    private const int GameCurrencyPriceDecimals = 4;

    /// <summary>Raise this when the rule gives other prices from the same offers (<see cref="ReferencePriceJobOptions.RemoveOwnPricesAbovePercent"/>).</summary>
    private const int RuleVersion = 2;

    /// <summary>A run that is not full starts this long before the previous successful run's start (ING-030 step 2).</summary>
    private static readonly TimeSpan ChangedSinceOverlap = TimeSpan.FromSeconds(60);

    private readonly IReferencePriceStore store;
    private readonly PriceEvidenceFilter evidenceFilter;
    private readonly ICacheInvalidationEventWriter cacheInvalidationEventWriter;
    private readonly IReadOnlyList<IReferencePriceStep> steps;
    private readonly IOptions<ReferencePriceJobOptions> options;
    private readonly IOptions<ReferencePriceJobCachingOptions> cachingOptions;
    private readonly TimeProvider timeProvider;
    private readonly ILogger<ReferencePriceJob> logger;

    public ReferencePriceJob(
        IReferencePriceStore store,
        PriceEvidenceFilter evidenceFilter,
        ICacheInvalidationEventWriter cacheInvalidationEventWriter,
        IEnumerable<IReferencePriceStep> steps,
        IOptions<ReferencePriceJobOptions> options,
        IOptions<ReferencePriceJobCachingOptions> cachingOptions,
        TimeProvider timeProvider,
        ILogger<ReferencePriceJob> logger)
    {
        ArgumentNullException.ThrowIfNull(steps);
        this.store = store;
        this.evidenceFilter = evidenceFilter;
        this.cacheInvalidationEventWriter = cacheInvalidationEventWriter;
        this.steps = [.. steps.OrderBy(step => step.Order)];
        this.options = options;
        this.cachingOptions = cachingOptions;
        this.timeProvider = timeProvider;
        this.logger = logger;
    }

    public string Name => nameof(ReferencePriceJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = options.Value;
        var state = context.SavedState is null
            ? StartRun(context, settings, await store.ReadRuleVersionAsync(cancellationToken).ConfigureAwait(false) < RuleVersion)
            : JsonSerializer.Deserialize<ReferencePriceJobState>(context.SavedState)
                ?? throw new InvalidOperationException("The saved state of ReferencePriceJob is empty.");

        var rule = new ReferencePriceRule(
            TimeSpan.FromMinutes(settings.MaximumAgeMinutes),
            settings.OutlierFactor,
            settings.TwoAskFactor,
            settings.MinimumMarketplaces);
        var stepRecomputedCount = 0;

        while (true)
        {
            if (stepRecomputedCount > 0 && timeProvider.GetUtcNow().UtcDateTime >= context.DeadlineUtc)
            {
                return JobStepResult.Continue(
                    JsonSerializer.Serialize(state),
                    stepRecomputedCount,
                    0,
                    null,
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"Recomputed {state.RecomputedCount} variants so far ({(state.IsFullRun ? "full" : "changed")} run); more to go."));
            }

            var batch = await store
                .ReadVariantBatchAsync(state.LastVariantIdentifier, state.ChangedSinceUtc, settings.BatchSize, cancellationToken)
                .ConfigureAwait(false);
            if (batch.Count == 0)
            {
                break;
            }

            await RecomputeBatchAsync(batch, state, rule, cancellationToken).ConfigureAwait(false);
            stepRecomputedCount += batch.Count;
            state = state with
            {
                LastVariantIdentifier = batch[^1],
                RecomputedCount = state.RecomputedCount + batch.Count,
            };
        }

        if (state.IsFirstRunOfRule)
        {
            await store.WriteRuleVersionAsync(RuleVersion, timeProvider.GetUtcNow().UtcDateTime, cancellationToken).ConfigureAwait(false);
        }

        var changedCount = await store.CountChangedVariantsAsync(state.CalculatedAtUtc, cancellationToken).ConfigureAwait(false);
        var tags = await InvalidationTagsAsync(state.CalculatedAtUtc, cancellationToken).ConfigureAwait(false);
        if (tags.Count > 0)
        {
            await cacheInvalidationEventWriter.WriteAsync(tags, purgesEdge: false, cancellationToken).ConfigureAwait(false);
        }

        LogCompleted(logger, state.IsFullRun, state.RecomputedCount, changedCount, tags.Count);
        return JobStepResult.Completed(
            stepRecomputedCount,
            0,
            string.Create(
                CultureInfo.InvariantCulture,
                $"Recomputed {state.RecomputedCount} variants ({(state.IsFullRun ? "full" : "changed")} run); {changedCount} prices changed; {tags.Count} cache tags."));
    }

    /// <summary>
    /// A run is full when there was no successful run before, or when the previous successful run started in an earlier
    /// window of <see cref="ReferencePriceJobOptions.FullRecalculationMinutes"/> (windows counted from the Unix epoch), so one
    /// run per window recomputes every variant.
    /// </summary>
    internal static bool IsFullRun(DateTime nowUtc, DateTime? previousSuccessStartedAtUtc, int fullRecalculationMinutes)
    {
        if (previousSuccessStartedAtUtc is not { } previous)
        {
            return true;
        }

        var window = TimeSpan.FromMinutes(fullRecalculationMinutes).Ticks;
        return (nowUtc.Ticks - DateTime.UnixEpoch.Ticks) / window != (previous.Ticks - DateTime.UnixEpoch.Ticks) / window;
    }

    /// <summary>
    /// The row of one variant. A summary with a null quantity is eligible (ING-030 step 3); because a listed lowest ask proves at
    /// least one listing, it is passed to the calculator as quantity 1. The highest bid is taken over every eligible row.
    /// </summary>
    internal static ReferencePriceRow Calculate(
        int variantIdentifier,
        IReadOnlyList<ReferencePriceAskRow> eligibleRows,
        ReferencePriceRule rule,
        DateTime calculatedAtUtc,
        decimal? previousDailyClose)
    {
        var asks = eligibleRows
            .Select(row => new MarketplaceAsk(row.MarketplaceIdentifier, row.LowestPrice, row.Quantity ?? 1, row.LastSeenAtUtc, true))
            .ToList();
        var ownRule = eligibleRows.Any(row => row.IsInGameExchange)
            ? rule with { PriceDecimals = GameCurrencyPriceDecimals }
            : rule with { CheapestOfferLeads = true };
        var result = ReferencePriceCalculator.Calculate(asks, ownRule, calculatedAtUtc, previousDailyClose);
        var highestBid = SpreadCalculator.HighestBid(eligibleRows.Select(row => row.HighestBuyOrderPrice));
        var spread = SpreadCalculator.Calculate(result.LowestPrice, highestBid);

        return new ReferencePriceRow(
            variantIdentifier,
            result.Price,
            result.LowestPrice,
            result.HighestPrice,
            result.LowestMarketplaceIdentifier,
            checked((byte)result.MarketplaceCount),
            PercentColumn.InRange(spread?.Percent),
            result.TotalQuantity,
            result.ListedValue,
            calculatedAtUtc);
    }

    /// <summary>
    /// Whether the new rule, and not the market, moved the price since the last run a few minutes ago. A single offer that keeps its price was not touched by it.
    /// </summary>
    internal static bool IsCorrected(ReferencePriceRow row, IReadOnlyDictionary<int, decimal> storedPrices, IEnumerable<ReferencePriceAskRow> asks, int limitPercent) =>
        storedPrices.TryGetValue(row.VariantIdentifier, out var stored)
        && !asks.Any(ask => ask.IsInGameExchange)
        && (row.Price is { } price
            ? asks.Skip(1).Any() && PriceEvidenceFilter.IsJump(stored, price, limitPercent)
            : asks.Any());

    private ReferencePriceJobState StartRun(JobStepContext context, ReferencePriceJobOptions settings, bool isFirstRunOfRule)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var calculatedAtUtc = new DateTime(now.Ticks - (now.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);
        var isFullRun = isFirstRunOfRule || IsFullRun(calculatedAtUtc, context.PreviousSuccessStartedAtUtc, settings.FullRecalculationMinutes);
        DateTime? changedSinceUtc = isFullRun ? null : context.PreviousSuccessStartedAtUtc!.Value - ChangedSinceOverlap;
        return new ReferencePriceJobState(calculatedAtUtc, isFullRun, changedSinceUtc, 0, 0, isFirstRunOfRule);
    }

    private async Task RecomputeBatchAsync(
        IReadOnlyList<int> batch,
        ReferencePriceJobState state,
        ReferencePriceRule rule,
        CancellationToken cancellationToken)
    {
        var first = batch[0];
        var last = batch[^1];
        var asks = await store
            .ReadEligibleAsksAsync(first, last, state.CalculatedAtUtc - rule.MaximumAge, cancellationToken)
            .ConfigureAwait(false);
        var closes = await store
            .ReadPreviousDailyClosesAsync(first, last, DateOnly.FromDateTime(state.CalculatedAtUtc), cancellationToken)
            .ConfigureAwait(false);
        var asksByVariant = asks.ToLookup(ask => ask.VariantIdentifier);

        var rows = new List<ReferencePriceRow>(batch.Count);
        foreach (var variant in batch)
        {
            decimal? close = closes.TryGetValue(variant, out var value) ? value : null;
            rows.Add(Calculate(variant, [.. asksByVariant[variant]], rule, state.CalculatedAtUtc, close));
        }

        var believable = await evidenceFilter.FilterAsync(rows, asksByVariant, closes, jumpsWait: !state.IsFirstRunOfRule, cancellationToken).ConfigureAwait(false);
        IReadOnlyList<int> corrected = [];
        if (state.IsFirstRunOfRule && options.Value.RemoveOwnPricesAbovePercent is { } limit)
        {
            var stored = await store.ReadStoredPricesAsync(first, last, cancellationToken).ConfigureAwait(false);
            corrected = [.. believable.Where(row => IsCorrected(row, stored, asksByVariant[row.VariantIdentifier], limit)).Select(row => row.VariantIdentifier)];
        }

        await store.UpsertAsync(believable, cancellationToken).ConfigureAwait(false);
        await store.RemoveOwnPricesAsync(corrected, cancellationToken).ConfigureAwait(false);

        foreach (var step in steps)
        {
            await step.ExecuteAsync(batch.ToArray(), state.IsFullRun, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// One <c>item:</c> tag per changed item when at most <c>Caching:MaximumItemTagsPerRun</c> items changed, otherwise one
    /// <c>prices:</c> tag per game (architecture section 3.4).
    /// </summary>
    private async Task<IReadOnlyList<string>> InvalidationTagsAsync(DateTime calculatedAtUtc, CancellationToken cancellationToken)
    {
        var maximumItemTags = cachingOptions.Value.MaximumItemTagsPerRun;
        var items = await store.ReadChangedItemsAsync(calculatedAtUtc, maximumItemTags + 1, cancellationToken).ConfigureAwait(false);
        if (items.Count == 0)
        {
            return [];
        }

        if (items.Count <= maximumItemTags)
        {
            return [.. items.Select(item => CacheTags.Item(item.ItemIdentifier))];
        }

        var games = await store.ReadChangedGamesAsync(calculatedAtUtc, cancellationToken).ConfigureAwait(false);
        return [.. games.Select(CacheTags.Prices)];
    }

    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Information,
        Message = "Reference price run (full: {IsFullRun}): {RecomputedCount} variants recomputed, {ChangedCount} changed, {TagCount} cache tags written.")]
    private static partial void LogCompleted(ILogger logger, bool isFullRun, int recomputedCount, int changedCount, int tagCount);
}
