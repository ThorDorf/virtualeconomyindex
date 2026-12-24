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
/// The close of one index for one day (task ING-036, product specification section 4.2):
/// <list type="number">
/// <item>A <c>Draft</c> index without constituents is constituted when the day after <c>day</c> is on or after its base date: candidates
/// from its <see cref="IIndexSelectionRule"/>, weights from <see cref="IndexWeightingCalculator"/>, value exactly the base value,
/// status <c>Live</c>.</item>
/// <item>A <c>Live</c> index gets its <c>Daily</c> row for <c>day</c> (00:00): the value at each constituent's close of <c>day</c>
/// through <see cref="IndexValueCalculator"/>, open, high and low from that day's hourly values, final when the quality gate passes.
/// A larger move becomes final once the closes of the following days confirm it (<see cref="IndexDailyCloseRules.IsConfirmedMove"/>).
/// A final row is never changed; a final close sets <c>previous_close_value</c> and writes the index tag with <c>purgesEdge</c> true.
/// A <c>DirectValue</c> index takes its close from its provider at 00:00 of the next day.</item>
/// <item>Constituents without a close for more than <c>Indexes:MaximumCarryForwardDays</c> end on <c>day</c>, and the remaining units are
/// rescaled through <see cref="IndexValueCalculator.RemoveConstituents"/> so the close is unchanged.</item>
/// <item>When the next day is the definition's <c>RebalanceDayOfMonth</c> and no constituent starts on it, the constituents are
/// replaced and the divisor set so that the value at the prices of <c>day</c> equals the close of <c>day</c>.</item>
/// </list>
/// </summary>
public sealed partial class IndexDailyCloseCalculator(
    IIndexDailyCloseStore store,
    DailyRollupRecomputer dailyRollupRecomputer,
    IEnumerable<IIndexSelectionRule> selectionRules,
    IEnumerable<IIndexDirectValueProvider> directValueProviders,
    ICacheInvalidationEventWriter cacheInvalidationEventWriter,
    IConfiguration configuration,
    IOptions<IndexDailyCloseJobOptions> gateOptions,
    IOptions<IndexCalculationJobOptions> indexOptions,
    TimeProvider timeProvider,
    ILogger<IndexDailyCloseCalculator> logger)
{
    /// <summary>Recomputes the daily rollups of <paramref name="day"/>, then closes every index; one index's failure does not stop the others.</summary>
    public async Task<IReadOnlyList<IndexCloseResult>> CloseAllAsync(DateOnly day, CancellationToken cancellationToken)
    {
        await dailyRollupRecomputer.RecomputeAsync(day, day, cancellationToken).ConfigureAwait(false);
        var results = new List<IndexCloseResult>();
        var failures = new List<Exception>();
        foreach (var index in await store.ReadIndexesAsync(cancellationToken).ConfigureAwait(false))
        {
            try
            {
                results.Add(await CloseDayAsync(index, day, cancellationToken).ConfigureAwait(false));
            }
#pragma warning disable CA1031 // One index's failure is logged and rethrown after the others are closed.
            catch (Exception exception) when (exception is not OperationCanceledException)
#pragma warning restore CA1031
            {
                LogFailed(logger, exception, index.Slug, day);
                failures.Add(exception);
                results.Add(new IndexCloseResult(index.Slug, "Failed", null, null, null));
            }
        }

        if (failures.Count > 0)
        {
            throw new AggregateException($"The daily close of {day:yyyy-MM-dd} failed for {failures.Count} index(es).", failures);
        }

        return results;
    }

    /// <summary>
    /// True when nothing is left to do for <paramref name="day"/>: every <c>Live</c> index has a final <c>Daily</c> row of that day
    /// and no <c>Draft</c> index is due for its first constitution.
    /// </summary>
    public async Task<bool> IsDayFinalAsync(DateOnly day, CancellationToken cancellationToken)
    {
        foreach (var index in await store.ReadIndexesAsync(cancellationToken).ConfigureAwait(false))
        {
            if (index.Status == nameof(IndexStatus.Draft))
            {
                if (index.CurrentConstituentCount == 0 && day.AddDays(1) >= index.BaseDate)
                {
                    return false;
                }

                continue;
            }

            if (await store.ReadDailyCloseAsync(index.Identifier, day, cancellationToken).ConfigureAwait(false) is not { IsFinal: true })
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>True when every <c>Live</c> index has a <c>Daily</c> row of <paramref name="day"/>, final or not. An index that became live after that day needs none.</summary>
    public async Task<bool> HasEveryCloseAsync(DateOnly day, CancellationToken cancellationToken)
    {
        foreach (var index in await store.ReadIndexesAsync(cancellationToken).ConfigureAwait(false))
        {
            if (index.Status == nameof(IndexStatus.Live)
                && index.BaseDate <= day
                && await store.ReadDailyCloseAsync(index.Identifier, day, cancellationToken).ConfigureAwait(false) is null)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Closes one index for <paramref name="day"/>.</summary>
    public async Task<IndexCloseResult> CloseDayAsync(CloseIndexRow index, DateOnly day, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(index);
        var definition = IndexDefinitionOptions.Read(configuration, index.ConfigurationKey);
        var nextDay = day.AddDays(1);

        if (index.Status == nameof(IndexStatus.Draft))
        {
            if (index.CurrentConstituentCount > 0 || nextDay < index.BaseDate || definition is null || definition.IsDirectValue)
            {
                return new IndexCloseResult(index.Slug, "NotDue", null, null, null);
            }

            var constituted = await RebalanceAsync(index, definition, day, index.BaseValue, makeLive: true, cancellationToken).ConfigureAwait(false);
            return new IndexCloseResult(index.Slug, constituted ? "Constituted" : "NoCandidates", constituted ? index.BaseValue : null, null, null);
        }

        if (definition is { IsDirectValue: true })
        {
            return await CloseDirectValueAsync(index, definition, day, cancellationToken).ConfigureAwait(false);
        }

        var rows = await store.ReadConstituentsAsync(index.Identifier, day, cancellationToken).ConfigureAwait(false);
        if (rows.Count == 0)
        {
            return new IndexCloseResult(index.Slug, "NoConstituents", null, null, null);
        }

        var settings = indexOptions.Value;
        var rule = new IndexValueRule(settings.MinimumCoveragePercent, settings.DecimalPlaces, settings.MaximumCarryForwardDays);
        var prices = rows.Select(row => IndexDailyCloseRules.ToConstituentPrice(row, day, settings.MaximumUnconfirmedChangePercent)).ToList();
        var value = IndexValueCalculator.Calculate(prices, index.Divisor, rule);
        var result = await WriteCloseAsync(index, day, value.Value, value.CoveragePercent, value.ConstituentCount, cancellationToken).ConfigureAwait(false);

        if (value.ConstituentsToRemove.Count > 0 && value.ConstituentsToRemove.Count < rows.Count && prices.All(price => price.Price is not null))
        {
            var removal = IndexValueCalculator.RemoveConstituents(prices, value.ConstituentsToRemove, index.Divisor);
            var fromDates = rows.ToDictionary(row => row.VariantIdentifier, row => row.EffectiveFromDate);
            await store.ChangeConstituentsAsync(
                index.Identifier,
                day,
                value.ConstituentsToRemove,
                [.. removal.Constituents.Select(constituent => new ConstituentWrite(constituent.VariantIdentifier, fromDates[constituent.VariantIdentifier], constituent.Units, constituent.Weight, constituent.Position))],
                [],
                removal.Divisor,
                makeLive: false,
                cancellationToken).ConfigureAwait(false);
            LogRemoved(logger, index.Slug, value.ConstituentsToRemove.Count, day);
        }

        if (definition is not null && definition.RebalanceDayOfMonth == nextDay.Day
            && !await store.HasConstituentsFromAsync(index.Identifier, nextDay, cancellationToken).ConfigureAwait(false))
        {
            var stored = await store.ReadDailyCloseAsync(index.Identifier, day, cancellationToken).ConfigureAwait(false);
            if (stored is null)
            {
                LogNoCloseForRebalance(logger, index.Slug, day);
            }
            else
            {
                await RebalanceAsync(index, definition, day, stored.Value, makeLive: false, cancellationToken).ConfigureAwait(false);
            }
        }

        return result;
    }

    private async Task<IndexCloseResult> CloseDirectValueAsync(CloseIndexRow index, IndexDefinitionOptions definition, DateOnly day, CancellationToken cancellationToken)
    {
        var provider = directValueProviders.FirstOrDefault(candidate =>
            string.Equals(candidate.SelectionRuleName, definition.SelectionRule?.Trim(), StringComparison.Ordinal));
        if (provider is null)
        {
            return new IndexCloseResult(index.Slug, "NoProvider", null, null, null);
        }

        var direct = await provider.GetValueAsync(index.Identifier, day.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc), cancellationToken).ConfigureAwait(false);
        decimal? rounded = direct is { } directValue
            ? Math.Round(directValue, indexOptions.Value.DecimalPlaces, MidpointRounding.AwayFromZero)
            : null;
        return await WriteCloseAsync(index, day, rounded, 100m, 0, cancellationToken).ConfigureAwait(false);
    }

    private async Task<IndexCloseResult> WriteCloseAsync(
        CloseIndexRow index,
        DateOnly day,
        decimal? close,
        decimal coveragePercent,
        short constituentCount,
        CancellationToken cancellationToken)
    {
        var existing = await store.ReadDailyCloseAsync(index.Identifier, day, cancellationToken).ConfigureAwait(false);
        if (existing is { IsFinal: true })
        {
            return new IndexCloseResult(index.Slug, "AlreadyFinal", existing.Value, null, true);
        }

        if (close is not { } value)
        {
            LogNotPublished(logger, index.Slug, day, coveragePercent);
            return new IndexCloseResult(index.Slug, "NotPublished", null, null, null);
        }

        var hourly = await store.ReadHourlyValuesAsync(index.Identifier, day, cancellationToken).ConfigureAwait(false);
        var (open, high, low) = IndexValueCalculator.DailySummary([.. hourly, value]);
        var staleAfterMinutes = configuration.GetValue("Freshness:StaleAfterMinutes", 360);
        var liveMarketplaces = await store.CountLiveMarketplacesAsync(timeProvider.GetUtcNow().UtcDateTime.AddMinutes(-staleAfterMinutes), index.IsInGameExchange, cancellationToken).ConfigureAwait(false);
        var previousFinal = await store.ReadPreviousFinalCloseAsync(index.Identifier, day, cancellationToken).ConfigureAwait(false);
        var (passed, change) = IndexDailyCloseRules.EvaluateGate(value, coveragePercent, liveMarketplaces, previousFinal, gateOptions.Value, index.IsInGameExchange);
        if (!passed)
        {
            var confirmedFrom = day.AddDays(-gateOptions.Value.ConfirmingCloses);
            var provisional = await store.ReadProvisionalClosesAsync(index.Identifier, confirmedFrom, day, cancellationToken).ConfigureAwait(false);
            if (IndexDailyCloseRules.IsConfirmedMove(value, day, coveragePercent, liveMarketplaces, provisional, gateOptions.Value, index.IsInGameExchange))
            {
                await store.ConfirmClosesAsync(index.Identifier, confirmedFrom, day, cancellationToken).ConfigureAwait(false);
                LogConfirmed(logger, index.Slug, confirmedFrom);
                passed = true;
            }
        }

        await store.UpsertDailyCloseAsync(
            new DailyCloseRow(index.Identifier, day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc), value, open, high, low, coveragePercent, constituentCount, passed),
            cancellationToken).ConfigureAwait(false);
        if (passed)
        {
            await cacheInvalidationEventWriter.WriteAsync([CacheTags.Index(index.Identifier)], purgesEdge: true, cancellationToken).ConfigureAwait(false);
        }

        LogClosed(logger, index.Slug, day, value, change, passed);
        return new IndexCloseResult(index.Slug, passed ? "Final" : "Provisional", value, change, passed);
    }

    /// <summary>The closes of <paramref name="day"/> as the value of the index counts them (<see cref="SteadyPrice"/>), so that a price that is wrong on the day of a rebalance sets no weight.</summary>
    private async Task<Dictionary<int, decimal>> ReadSteadyClosesAsync(IReadOnlyCollection<int> variantIdentifiers, DateOnly day, CancellationToken cancellationToken)
    {
        var closes = await store.ReadClosesAsync(variantIdentifiers, day, cancellationToken).ConfigureAwait(false);
        var previous = await store.ReadClosesAsync(variantIdentifiers, day.AddDays(-1), cancellationToken).ConfigureAwait(false);
        var earlier = await store.ReadClosesAsync(variantIdentifiers, day.AddDays(-2), cancellationToken).ConfigureAwait(false);
        return closes.ToDictionary(
            close => close.Key,
            close => SteadyPrice.Of(
                close.Value,
                previous.TryGetValue(close.Key, out var before) ? before : null,
                earlier.TryGetValue(close.Key, out var beforeThat) ? beforeThat : null,
                indexOptions.Value.MaximumUnconfirmedChangePercent));
    }

    /// <summary>Replaces the constituents from the day after <paramref name="day"/> so the value at the prices of <paramref name="day"/> is <paramref name="valueAtRebalance"/>.</summary>
    private async Task<bool> RebalanceAsync(
        CloseIndexRow index,
        IndexDefinitionOptions definition,
        DateOnly day,
        decimal valueAtRebalance,
        bool makeLive,
        CancellationToken cancellationToken)
    {
        var rule = selectionRules.FirstOrDefault(candidate =>
            string.Equals(candidate.SelectionRuleName, definition.SelectionRule?.Trim(), StringComparison.Ordinal));
        if (rule is null)
        {
            LogNoSelectionRule(logger, index.Slug, definition.SelectionRule);
            return false;
        }

        var candidates = await rule.SelectAsync(definition, index.Identifier, day, cancellationToken).ConfigureAwait(false);
        var closes = await ReadSteadyClosesAsync([.. candidates.Select(candidate => candidate.VariantIdentifier)], day, cancellationToken).ConfigureAwait(false);
        var priced = candidates
            .Where(candidate => closes.ContainsKey(candidate.VariantIdentifier) && candidate.WeightingValue > 0m)
            .GroupBy(candidate => candidate.VariantIdentifier)
            .Select(group => group.First())
            .ToList();
        // The same minimum at every rebalance: after a marketplace outage the index keeps its constituents instead of shrinking to a few.
        var minimum = Math.Max(1, definition.MinimumConstituents > 0 ? definition.MinimumConstituents : definition.ConstituentCount);
        if (priced.Count < minimum)
        {
            LogNoCandidates(logger, index.Slug, priced.Count, minimum, day);
            return false;
        }

        var maximumWeightPercent = configuration.GetValue<decimal?>($"{IndexDefinitionOptions.SectionPath(definition.Slug)}:Rule:MaximumWeightPercent");
        var weights = IndexDailyCloseRules.Weights(definition.Weighting, [.. priced.Select(candidate => definition.IsBasketCost ? candidate.WeightingValue * closes[candidate.VariantIdentifier] : candidate.WeightingValue)], maximumWeightPercent);
        var rebalance = IndexWeightingCalculator.Rebalance(
            [.. priced.Select(candidate => new WeightingCandidate(candidate.VariantIdentifier, candidate.WeightingValue, closes[candidate.VariantIdentifier]))],
            weights,
            valueAtRebalance);

        var current = makeLive ? [] : await store.ReadConstituentsAsync(index.Identifier, day, cancellationToken).ConfigureAwait(false);
        var nextDay = day.AddDays(1);
        await store.ChangeConstituentsAsync(
            index.Identifier,
            day,
            [.. current.Select(row => row.VariantIdentifier)],
            [],
            [.. rebalance.Constituents.Select(constituent => new ConstituentWrite(constituent.VariantIdentifier, nextDay, constituent.Units, constituent.Weight, constituent.Position))],
            rebalance.Divisor,
            makeLive,
            cancellationToken).ConfigureAwait(false);
        LogRebalanced(logger, index.Slug, rebalance.Constituents.Count, nextDay);
        return true;
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Index {IndexSlug}: close of {Day:yyyy-MM-dd} is {Close}, change {ChangePercent} percent, quality gate passed {GatePassed}.")]
    private static partial void LogClosed(ILogger logger, string indexSlug, DateOnly day, decimal close, decimal? changePercent, bool gatePassed);

    [LoggerMessage(EventId = 2, Level = LogLevel.Warning, Message = "Index {IndexSlug}: no close for {Day:yyyy-MM-dd}; coverage {CoveragePercent} percent or a constituent without any price.")]
    private static partial void LogNotPublished(ILogger logger, string indexSlug, DateOnly day, decimal coveragePercent);

    [LoggerMessage(EventId = 3, Level = LogLevel.Information, Message = "Index {IndexSlug}: {RemovedCount} constituents without a price ended on {Day:yyyy-MM-dd}.")]
    private static partial void LogRemoved(ILogger logger, string indexSlug, int removedCount, DateOnly day);

    [LoggerMessage(EventId = 4, Level = LogLevel.Information, Message = "Index {IndexSlug}: {ConstituentCount} constituents from {EffectiveFromDate:yyyy-MM-dd}.")]
    private static partial void LogRebalanced(ILogger logger, string indexSlug, int constituentCount, DateOnly effectiveFromDate);

    [LoggerMessage(EventId = 5, Level = LogLevel.Warning, Message = "Index {IndexSlug}: no selection rule '{SelectionRule}' is registered; no rebalance.")]
    private static partial void LogNoSelectionRule(ILogger logger, string indexSlug, string? selectionRule);

    [LoggerMessage(EventId = 6, Level = LogLevel.Warning, Message = "Index {IndexSlug}: {CandidateCount} candidates with a close on {Day:yyyy-MM-dd}, {MinimumCount} needed; no rebalance.")]
    private static partial void LogNoCandidates(ILogger logger, string indexSlug, int candidateCount, int minimumCount, DateOnly day);

    [LoggerMessage(EventId = 7, Level = LogLevel.Warning, Message = "Index {IndexSlug}: no close of {Day:yyyy-MM-dd} to rebalance at.")]
    private static partial void LogNoCloseForRebalance(ILogger logger, string indexSlug, DateOnly day);

    [LoggerMessage(EventId = 9, Level = LogLevel.Information, Message = "Index {IndexSlug}: the larger move of {Day:yyyy-MM-dd} is confirmed by the closes after it; its provisional closes are final.")]
    private static partial void LogConfirmed(ILogger logger, string indexSlug, DateOnly day);

    [LoggerMessage(EventId = 8, Level = LogLevel.Critical, Message = "Index {IndexSlug}: the daily close of {Day:yyyy-MM-dd} failed.")]
    private static partial void LogFailed(ILogger logger, Exception exception, string indexSlug, DateOnly day);
}
