using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.DailyRollupJob;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;

/// <summary>
/// The daily close of one index and day, then the removal of constituents that lost their price and the monthly rebalance (task
/// ING-036; product specification section 4.2; growth playbook section 3.1). Public and scoped: <see cref="IndexDailyCloseJob"/>
/// calls it for yesterday, the replay command (ING-047) for older days.
/// <list type="number">
/// <item>The daily rows of the day are recomputed through <see cref="DailyRollupRecomputer"/> (once per day and instance).</item>
/// <item>The close is <see cref="IndexValueCalculator.Calculate"/> over the current constituents with their
/// <c>reference_price_daily</c> close of the day (the last valid price before 00:00, carried forward while a variant has no
/// reference price) and the index's <c>units</c> and <c>divisor</c>. A <c>DirectValue</c> index takes its value at 00:00 after the
/// day from its <see cref="IIndexDirectValueProvider"/>. The <c>Daily</c> row gets open, high and low from the day's hourly values
/// and the close.</item>
/// <item>The quality gate <c>Distribution:QualityGate</c> decides <c>is_final</c>. A final row is never changed. A new final close
/// sets <c>indexes.previous_close_value</c> and writes the tag <c>index:{identifier}</c> with <c>purgesEdge</c> true.</item>
/// <item>A constituent without a reference price for more than <c>Indexes:MaximumCarryForwardDays</c> gets <c>effective_to_date</c>
/// = the day; <see cref="IndexValueCalculator.RemoveConstituents"/> rescales the rest so the close is unchanged.</item>
/// <item>When the next day is the definition's <c>RebalanceDayOfMonth</c> and no row starts on it, the selection rule's candidates
/// and <see cref="IndexWeightingCalculator"/> give new constituents from the next day, with the divisor that keeps the close. An
/// index without constituents is constituted the same way once the next day reaches its <c>base_date</c>, at exactly
/// <c>base_value</c>, and becomes <c>Live</c>.</item>
/// </list>
/// Every write is idempotent: a rerun finds the final row, the removed constituents closed and the rebalance rows present; once
/// the constituents changed at a close, a rerun keeps that close's stored row as it is.
/// A failure throws <see cref="IndexDailyCloseException"/> (or the underlying error).
/// </summary>
public sealed partial class IndexDailyCloseCalculator
{
    /// <summary>The <c>Weighting</c> of an equal-weight index.</summary>
    public const string EqualWeighting = "Equal";

    /// <summary>The <c>Weighting</c> of an index weighted by capitalisation with a cap of <c>Rule:MaximumWeightPercent</c> per constituent.</summary>
    public const string CapitalisationWeightedCappedWeighting = "CapitalisationWeightedCapped";

    /// <summary>The key, under the definition's section, of the cap of <see cref="CapitalisationWeightedCappedWeighting"/>.</summary>
    public const string MaximumWeightPercentKey = "Rule:MaximumWeightPercent";

    /// <summary>The scale of <c>indexes.divisor DECIMAL(30,10)</c>.</summary>
    private const int DivisorDecimalPlaces = 10;

    private const int PercentDecimalPlaces = 2;

    private readonly IIndexDailyCloseStore store;
    private readonly DailyRollupRecomputer dailyRollupRecomputer;
    private readonly IReadOnlyList<IIndexSelectionRule> selectionRules;
    private readonly IReadOnlyList<IIndexDirectValueProvider> directValueProviders;
    private readonly ICacheInvalidationEventWriter cacheInvalidationEventWriter;
    private readonly IConfiguration configuration;
    private readonly IndexCalculationJobOptions indexOptions;
    private readonly IndexDailyCloseJobOptions gateOptions;
    private readonly IndexDailyCloseFreshnessOptions freshnessOptions;
    private readonly ILogger<IndexDailyCloseCalculator> logger;
    private readonly HashSet<DateOnly> recomputedDays = [];

    internal IndexDailyCloseCalculator(
        IIndexDailyCloseStore store,
        DailyRollupRecomputer dailyRollupRecomputer,
        IEnumerable<IIndexSelectionRule> selectionRules,
        IEnumerable<IIndexDirectValueProvider> directValueProviders,
        ICacheInvalidationEventWriter cacheInvalidationEventWriter,
        IConfiguration configuration,
        IOptions<IndexCalculationJobOptions> indexOptions,
        IOptions<IndexDailyCloseJobOptions> gateOptions,
        IOptions<IndexDailyCloseFreshnessOptions> freshnessOptions,
        ILogger<IndexDailyCloseCalculator> logger)
    {
        ArgumentNullException.ThrowIfNull(selectionRules);
        ArgumentNullException.ThrowIfNull(directValueProviders);
        ArgumentNullException.ThrowIfNull(indexOptions);
        ArgumentNullException.ThrowIfNull(gateOptions);
        ArgumentNullException.ThrowIfNull(freshnessOptions);
        this.store = store;
        this.dailyRollupRecomputer = dailyRollupRecomputer;
        this.selectionRules = [.. selectionRules];
        this.directValueProviders = [.. directValueProviders];
        this.cacheInvalidationEventWriter = cacheInvalidationEventWriter;
        this.configuration = configuration;
        this.indexOptions = indexOptions.Value;
        this.gateOptions = gateOptions.Value;
        this.freshnessOptions = freshnessOptions.Value;
        this.logger = logger;
    }

    /// <summary>The identifiers of the indexes the job closes: every <c>Live</c> index and every <c>Draft</c> index (which may be constituted).</summary>
    public Task<IReadOnlyList<short>> ReadIndexIdentifiersToCloseAsync(CancellationToken cancellationToken) =>
        store.ReadIndexIdentifiersToCloseAsync(cancellationToken);

    /// <summary>Closes <paramref name="day"/> for one index, then removes, rebalances or constitutes as the rules above say.</summary>
    public async Task<IndexCloseResult> CloseDayAsync(short indexIdentifier, DateOnly day, CancellationToken cancellationToken)
    {
        var index = await store.ReadIndexAsync(indexIdentifier, cancellationToken).ConfigureAwait(false)
            ?? throw new IndexDailyCloseException(string.Create(CultureInfo.InvariantCulture, $"The index {indexIdentifier} does not exist."));
        var definition = IndexDefinitionOptions.Read(configuration, index.ConfigurationKey);
        var isLive = string.Equals(index.Status, nameof(IndexStatus.Live), StringComparison.Ordinal);
        var isDraft = string.Equals(index.Status, nameof(IndexStatus.Draft), StringComparison.Ordinal);

        if (definition is { IsDirectValue: true })
        {
            return isLive
                ? await CloseDirectValueAsync(index, definition, day, cancellationToken).ConfigureAwait(false)
                : NoClose(index, day, IndexConstituentChangeKind.None);
        }

        if (!isLive && !isDraft)
        {
            return NoClose(index, day, IndexConstituentChangeKind.None);
        }

        await RecomputeDailyRowsAsync(day, cancellationToken).ConfigureAwait(false);
        var rows = await store.ReadCurrentConstituentsAsync(index.Identifier, day, cancellationToken).ConfigureAwait(false);
        if (rows.Count == 0)
        {
            var constituted = await ConstituteFirstAsync(index, definition, day, cancellationToken).ConfigureAwait(false);
            return NoClose(index, day, constituted ? IndexConstituentChangeKind.FirstConstitution : IndexConstituentChangeKind.None);
        }

        if (!isLive || day < index.BaseDate)
        {
            return NoClose(index, day, IndexConstituentChangeKind.None);
        }

        // After a removal or rebalance at this close the current constituents are no longer those of the day, so a rerun keeps
        // the stored row instead of recalculating it (rule 6); only the idempotent rebalance check runs again.
        var stored = await store.ReadDailyCloseAsync(index.Identifier, day, cancellationToken).ConfigureAwait(false);
        if (stored is not null && await store.HasConstituentsEndingOnAsync(index.Identifier, day, cancellationToken).ConfigureAwait(false))
        {
            LogKept(logger, index.Slug, day, stored.Value, stored.IsFinal ? "final" : "provisional");
            var keptChange = definition is not null
                && IsRebalanceDay(definition, day)
                && !await store.HasConstituentsFromAsync(index.Identifier, day.AddDays(1), cancellationToken).ConfigureAwait(false)
                && await ReplaceConstituentsAsync(index, definition, day, stored.Value, makeLive: false, cancellationToken).ConfigureAwait(false)
                    ? IndexConstituentChangeKind.Rebalanced
                    : IndexConstituentChangeKind.None;
            var keptKind = stored.IsFinal ? IndexCloseKind.AlreadyFinal : IndexCloseKind.ProvisionalKept;
            return new IndexCloseResult(index.Identifier, index.Slug, day, keptKind, stored.Value, null, keptChange, 0);
        }

        // The close is always stored; a low coverage makes it provisional through the gate instead of hiding it.
        var rule = new IndexValueRule(0m, indexOptions.DecimalPlaces, indexOptions.MaximumCarryForwardDays);
        var prices = rows.Select(row => ToConstituentPrice(row, day)).ToList();
        var result = IndexValueCalculator.Calculate(prices, index.Divisor, rule);
        if (result.Value is not { } calculated)
        {
            throw new IndexDailyCloseException(string.Create(
                CultureInfo.InvariantCulture,
                $"Index {index.Slug}: a constituent has no daily close on {day:yyyy-MM-dd}, so the close cannot be calculated."));
        }

        var pricedPercent = Math.Round(prices.Count(price => price.IsFresh) * 100m / prices.Count, PercentDecimalPlaces, MidpointRounding.AwayFromZero);
        var (kind, closeValue, gate) = await StoreCloseAsync(index, day, calculated, result.CoveragePercent, result.ConstituentCount, pricedPercent, cancellationToken).ConfigureAwait(false);

        var change = IndexConstituentChangeKind.None;
        if (result.ConstituentsToRemove.Count > 0)
        {
            await RemoveConstituentsAsync(index, day, prices, result.ConstituentsToRemove, cancellationToken).ConfigureAwait(false);
            change = IndexConstituentChangeKind.Removed;
        }

        if (definition is not null
            && IsRebalanceDay(definition, day)
            && !await store.HasConstituentsFromAsync(index.Identifier, day.AddDays(1), cancellationToken).ConfigureAwait(false)
            && await ReplaceConstituentsAsync(index, definition, day, closeValue, makeLive: false, cancellationToken).ConfigureAwait(false))
        {
            change = IndexConstituentChangeKind.Rebalanced;
        }

        return new IndexCloseResult(index.Identifier, index.Slug, day, kind, closeValue, gate, change, result.ConstituentsToRemove.Count);
    }

    /// <summary>
    /// The price of one constituent at the close of <paramref name="day"/> for <see cref="IndexValueCalculator"/>: its daily close of the
    /// day, fresh when it had a reference price at the end of the day; otherwise not fresh, with the whole days since the day it lost it.
    /// </summary>
    internal static ConstituentPrice ToConstituentPrice(ConstituentCloseRow row, DateOnly day)
    {
        ArgumentNullException.ThrowIfNull(row);

        var (hasPrice, daysWithoutPrice) = PriceStateAtClose(row, day);
        var isFresh = hasPrice && row.ClosePrice is not null;
        return new ConstituentPrice(row.VariantIdentifier, row.Units, row.Weight, row.ClosePrice, isFresh, isFresh ? 0 : daysWithoutPrice);
    }

    /// <summary>
    /// Whether the variant had a reference price at the end of <paramref name="day"/> and, if not, the whole days from the day it lost
    /// it to <paramref name="day"/>. The newest <c>reference_price_hourly</c> row before the end of the day decides (a row is written
    /// whenever the price changes, a null price when it is lost); without one, the <c>reference_prices</c> row when it last changed
    /// before the end of the day; otherwise its current state, with 0 days.
    /// </summary>
    internal static (bool HasPrice, int DaysWithoutPrice) PriceStateAtClose(ConstituentCloseRow row, DateOnly day)
    {
        ArgumentNullException.ThrowIfNull(row);

        var endOfDayUtc = day.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        if (row.LastHourlyBucketUtc is { } bucketStartUtc)
        {
            return row.LastHourlyHasPrice ? (true, 0) : (false, DaysFrom(bucketStartUtc, day));
        }

        if (row.HasReferencePriceRow && row.ReferencePriceChangedAtUtc is { } changedAtUtc && changedAtUtc < endOfDayUtc)
        {
            return row.HasCurrentReferencePrice ? (true, 0) : (false, DaysFrom(changedAtUtc, day));
        }

        return (row.HasCurrentReferencePrice, 0);
    }

    /// <summary>True when the day after <paramref name="day"/> is the definition's <c>RebalanceDayOfMonth</c>.</summary>
    internal static bool IsRebalanceDay(IndexDefinitionOptions definition, DateOnly day)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return definition.RebalanceDayOfMonth > 0 && day.AddDays(1).Day == definition.RebalanceDayOfMonth;
    }

    private static int DaysFrom(DateTime timeUtc, DateOnly day) =>
        Math.Max(0, day.DayNumber - DateOnly.FromDateTime(timeUtc).DayNumber);

    private static IndexCloseResult NoClose(CloseIndexRow index, DateOnly day, IndexConstituentChangeKind change) =>
        new(index.Identifier, index.Slug, day, IndexCloseKind.NoClose, null, null, change, 0);

    private async Task RecomputeDailyRowsAsync(DateOnly day, CancellationToken cancellationToken)
    {
        if (recomputedDays.Add(day))
        {
            await dailyRollupRecomputer.RecomputeAsync(day, day, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task<IndexCloseResult> CloseDirectValueAsync(
        CloseIndexRow index,
        IndexDefinitionOptions definition,
        DateOnly day,
        CancellationToken cancellationToken)
    {
        var provider = directValueProviders.FirstOrDefault(candidate =>
            string.Equals(candidate.SelectionRuleName, definition.SelectionRule?.Trim(), StringComparison.Ordinal))
            ?? throw new IndexDailyCloseException($"Index {index.Slug}: no direct value provider is registered for the selection rule '{definition.SelectionRule}'.");

        var closeAtUtc = day.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var value = await provider.GetValueAsync(index.Identifier, closeAtUtc, cancellationToken).ConfigureAwait(false)
            ?? throw new IndexDailyCloseException(string.Create(
                CultureInfo.InvariantCulture,
                $"Index {index.Slug}: the direct value provider has no value at {closeAtUtc:yyyy-MM-dd HH:mm}."));

        // Rounded as IndexValueCalculator rounds a value (PROD-3); a direct value has no constituents, so coverage and priced share are 100.
        var rounded = Math.Round(value, indexOptions.DecimalPlaces, MidpointRounding.AwayFromZero);
        var (kind, closeValue, gate) = await StoreCloseAsync(index, day, rounded, 100m, 0, 100m, cancellationToken).ConfigureAwait(false);
        return new IndexCloseResult(index.Identifier, index.Slug, day, kind, closeValue, gate, IndexConstituentChangeKind.None, 0);
    }

    private async Task<(IndexCloseKind Kind, decimal CloseValue, IndexQualityGateResult? Gate)> StoreCloseAsync(
        CloseIndexRow index,
        DateOnly day,
        decimal value,
        decimal coveragePercent,
        short constituentCount,
        decimal pricedConstituentPercent,
        CancellationToken cancellationToken)
    {
        var stored = await store.ReadDailyCloseAsync(index.Identifier, day, cancellationToken).ConfigureAwait(false);
        if (stored is { IsFinal: true })
        {
            LogAlreadyFinal(logger, index.Slug, day, stored.Value);
            return (IndexCloseKind.AlreadyFinal, stored.Value, null);
        }

        var closeAtUtc = day.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var previousFinalClose = await store.ReadPreviousFinalCloseAsync(index.Identifier, day, cancellationToken).ConfigureAwait(false);
        var liveMarketplaceCount = await store.CountLiveMarketplacesAsync(
            closeAtUtc.AddMinutes(-freshnessOptions.StaleAfterMinutes),
            cancellationToken).ConfigureAwait(false);

        decimal? changePercent = previousFinalClose is > 0m and var previous ? (value - previous) / previous * 100m : null;
        var passed = pricedConstituentPercent >= gateOptions.MinimumPricedConstituentPercent
            && liveMarketplaceCount >= gateOptions.MinimumLiveMarketplaces
            && (changePercent is not { } change || Math.Abs(change) <= gateOptions.MaximumAbsoluteDailyChangePercent);
        var gate = new IndexQualityGateResult(
            pricedConstituentPercent,
            liveMarketplaceCount,
            changePercent is { } unrounded ? Math.Round(unrounded, PercentDecimalPlaces, MidpointRounding.AwayFromZero) : null,
            passed);

        var hourlyValues = await store.ReadHourlyValuesAsync(index.Identifier, day, cancellationToken).ConfigureAwait(false);
        var (open, high, low) = IndexValueCalculator.DailySummary([.. hourlyValues, value]);
        var close = new DailyCloseValue(
            index.Identifier,
            day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            value,
            open,
            high,
            low,
            coveragePercent,
            constituentCount,
            passed);
        if (!await store.WriteDailyCloseAsync(close, cancellationToken).ConfigureAwait(false))
        {
            var final = await store.ReadDailyCloseAsync(index.Identifier, day, cancellationToken).ConfigureAwait(false);
            return (IndexCloseKind.AlreadyFinal, final?.Value ?? value, null);
        }

        if (passed)
        {
            await cacheInvalidationEventWriter.WriteAsync([CacheTags.Index(index.Identifier)], purgesEdge: true, cancellationToken).ConfigureAwait(false);
        }

        LogClosed(logger, index.Slug, day, value, gate.ChangePercent, passed ? "passed" : "failed", pricedConstituentPercent, liveMarketplaceCount);
        return (passed ? IndexCloseKind.Final : IndexCloseKind.Provisional, value, gate);
    }

    private async Task RemoveConstituentsAsync(
        CloseIndexRow index,
        DateOnly day,
        IReadOnlyList<ConstituentPrice> prices,
        IReadOnlyList<int> variantIdentifiersToRemove,
        CancellationToken cancellationToken)
    {
        var removal = IndexValueCalculator.RemoveConstituents(prices, variantIdentifiersToRemove, index.Divisor);
        var remaining = removal.Constituents
            .Select(constituent => new ConstituentChange(constituent.VariantIdentifier, constituent.Units, constituent.Weight, constituent.Position))
            .ToList();
        var divisor = Math.Round(removal.Divisor, DivisorDecimalPlaces, MidpointRounding.AwayFromZero);
        await store.RemoveConstituentsAsync(index.Identifier, day, variantIdentifiersToRemove, remaining, divisor, cancellationToken).ConfigureAwait(false);
        await cacheInvalidationEventWriter.WriteAsync([CacheTags.Index(index.Identifier)], purgesEdge: true, cancellationToken).ConfigureAwait(false);
        LogRemoved(logger, index.Slug, day, variantIdentifiersToRemove.Count, indexOptions.MaximumCarryForwardDays, remaining.Count);
    }

    private async Task<bool> ConstituteFirstAsync(
        CloseIndexRow index,
        IndexDefinitionOptions? definition,
        DateOnly day,
        CancellationToken cancellationToken)
    {
        var firstDay = day.AddDays(1);
        if (definition is null || firstDay < index.BaseDate)
        {
            return false;
        }

        if (await store.HasConstituentsFromAsync(index.Identifier, firstDay, cancellationToken).ConfigureAwait(false))
        {
            return false;
        }

        return await ReplaceConstituentsAsync(index, definition, day, index.BaseValue, makeLive: true, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Selects, weights and stores the constituents from the day after <paramref name="day"/>, with the divisor that makes their value at
    /// the closes of <paramref name="day"/> equal <paramref name="value"/>. Returns false when the rows already existed.
    /// </summary>
    private async Task<bool> ReplaceConstituentsAsync(
        CloseIndexRow index,
        IndexDefinitionOptions definition,
        DateOnly day,
        decimal value,
        bool makeLive,
        CancellationToken cancellationToken)
    {
        var rule = selectionRules.FirstOrDefault(candidate =>
            string.Equals(candidate.SelectionRuleName, definition.SelectionRule?.Trim(), StringComparison.Ordinal))
            ?? throw new IndexDailyCloseException($"Index {index.Slug}: no selection rule is registered for '{definition.SelectionRule}'.");

        var candidates = await rule.SelectAsync(definition, index.Identifier, day, cancellationToken).ConfigureAwait(false);
        var closePrices = await store.ReadClosePricesAsync([.. candidates.Select(candidate => candidate.VariantIdentifier)], day, cancellationToken).ConfigureAwait(false);
        var priced = candidates
            .Where(candidate => closePrices.ContainsKey(candidate.VariantIdentifier) && candidate.WeightingValue > 0m)
            .ToList();
        if (priced.Count < candidates.Count)
        {
            LogCandidatesLeftOut(logger, index.Slug, day, candidates.Count - priced.Count);
        }

        if (priced.Count == 0)
        {
            throw new IndexDailyCloseException(string.Create(
                CultureInfo.InvariantCulture,
                $"Index {index.Slug}: the selection rule '{definition.SelectionRule}' gave no candidate with a daily close on {day:yyyy-MM-dd}."));
        }

        var weights = Weights(index, definition, priced);
        var rebalance = IndexWeightingCalculator.Rebalance(
            [.. priced.Select(candidate => new WeightingCandidate(candidate.VariantIdentifier, candidate.WeightingValue, closePrices[candidate.VariantIdentifier]))],
            weights,
            value);
        var constituents = rebalance.Constituents
            .Select(constituent => new ConstituentChange(constituent.VariantIdentifier, constituent.Units, constituent.Weight, constituent.Position))
            .ToList();
        var divisor = Math.Round(rebalance.Divisor, DivisorDecimalPlaces, MidpointRounding.AwayFromZero);
        if (!await store.ReplaceConstituentsAsync(index.Identifier, day, constituents, divisor, makeLive, cancellationToken).ConfigureAwait(false))
        {
            return false;
        }

        await cacheInvalidationEventWriter.WriteAsync([CacheTags.Index(index.Identifier)], purgesEdge: true, cancellationToken).ConfigureAwait(false);
        var firstDay = day.AddDays(1);
        LogReplaced(logger, index.Slug, makeLive ? "constituted" : "rebalanced", firstDay, constituents.Count, value);
        return true;
    }

    private IReadOnlyList<decimal> Weights(CloseIndexRow index, IndexDefinitionOptions definition, List<IndexCandidate> candidates)
    {
        var weighting = definition.Weighting?.Trim();
        if (string.Equals(weighting, EqualWeighting, StringComparison.OrdinalIgnoreCase))
        {
            return IndexWeightingCalculator.EqualWeights(candidates.Count);
        }

        if (string.Equals(weighting, CapitalisationWeightedCappedWeighting, StringComparison.OrdinalIgnoreCase))
        {
            var key = $"{IndexDefinitionOptions.SectionPath(index.ConfigurationKey)}:{MaximumWeightPercentKey}";
            if (!decimal.TryParse(configuration[key], NumberStyles.Number, CultureInfo.InvariantCulture, out var maximumWeightPercent))
            {
                throw new IndexDailyCloseException($"Index {index.Slug}: {key} is missing or not a number.");
            }

            return IndexWeightingCalculator.CappedProportionalWeights([.. candidates.Select(candidate => candidate.WeightingValue)], maximumWeightPercent / 100m);
        }

        throw new IndexDailyCloseException($"Index {index.Slug}: the weighting '{definition.Weighting}' is not known.");
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Index {IndexSlug} close of {Day:yyyy-MM-dd}: {Close}, change {ChangePercent} percent, gate {GateResult} (priced {PricedConstituentPercent} percent, {LiveMarketplaceCount} live marketplaces).")]
    private static partial void LogClosed(ILogger logger, string indexSlug, DateOnly day, decimal close, decimal? changePercent, string gateResult, decimal pricedConstituentPercent, int liveMarketplaceCount);

    [LoggerMessage(EventId = 2, Level = LogLevel.Information, Message = "Index {IndexSlug} close of {Day:yyyy-MM-dd} is already final at {Close}; it is left as it is.")]
    private static partial void LogAlreadyFinal(ILogger logger, string indexSlug, DateOnly day, decimal close);

    [LoggerMessage(EventId = 6, Level = LogLevel.Information, Message = "Index {IndexSlug} close of {Day:yyyy-MM-dd} is kept {State} at {Close}: its constituents already changed at that close.")]
    private static partial void LogKept(ILogger logger, string indexSlug, DateOnly day, decimal close, string state);

    [LoggerMessage(EventId = 3, Level = LogLevel.Warning, Message = "Index {IndexSlug}: {RemovedCount} constituents without a reference price for more than {MaximumCarryForwardDays} days were removed at the close of {Day:yyyy-MM-dd}; {RemainingCount} remain.")]
    private static partial void LogRemoved(ILogger logger, string indexSlug, DateOnly day, int removedCount, int maximumCarryForwardDays, int remainingCount);

    [LoggerMessage(EventId = 4, Level = LogLevel.Warning, Message = "Index {IndexSlug}: {LeftOutCount} candidates without a daily close on {Day:yyyy-MM-dd} or without a weighting value were left out.")]
    private static partial void LogCandidatesLeftOut(ILogger logger, string indexSlug, DateOnly day, int leftOutCount);

    [LoggerMessage(EventId = 5, Level = LogLevel.Information, Message = "Index {IndexSlug} {Action} from {EffectiveFromDate:yyyy-MM-dd} with {ConstituentCount} constituents at the value {Value}.")]
    private static partial void LogReplaced(ILogger logger, string indexSlug, string action, DateOnly effectiveFromDate, int constituentCount, decimal value);
}
