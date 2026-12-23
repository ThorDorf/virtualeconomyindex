using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;

namespace VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob;

/// <summary>
/// <see cref="IIndexCalculationRunner"/> (task ING-035, product specification section 4.2). For each <c>Live</c> index:
/// <list type="bullet">
/// <item>A definition with <c>Weighting</c> <c>DirectValue</c> takes its value from the <see cref="IIndexDirectValueProvider"/> whose
/// name equals its <c>SelectionRule</c>, rounded to <c>Indexes:DecimalPlaces</c>, with coverage 100.</item>
/// <item>Any other index takes its current constituents (<c>effective_to_date</c> null). Each constituent's price is its
/// reference price, else its newest daily close at most <c>Indexes:MaximumCarryForwardDays</c> old. Value, coverage and count are
/// a call of <see cref="IndexValueCalculator.Calculate"/> with the index's <c>units</c> and <c>divisor</c> (rule 10).</item>
/// <item>An index without constituents and without a provider is skipped. A value under <c>Indexes:MinimumCoveragePercent</c>, or
/// one that cannot be calculated, is not published: nothing is written and a <c>Warning</c> is logged.</item>
/// <item>A published value is upserted as the <c>Hourly</c> row of the hour of <c>asOfUtc</c> and becomes
/// <c>indexes.current_value</c>; when the stored figures changed, the tag <c>index:{identifier}</c> is written with
/// <c>purgesEdge</c> false.</item>
/// </list>
/// </summary>
public sealed partial class IndexCalculationRunner : IIndexCalculationRunner
{
    private readonly IIndexCalculationStore store;
    private readonly IReadOnlyList<IIndexDirectValueProvider> directValueProviders;
    private readonly ICacheInvalidationEventWriter cacheInvalidationEventWriter;
    private readonly IConfiguration configuration;
    private readonly IOptions<IndexCalculationJobOptions> options;
    private readonly ILogger<IndexCalculationRunner> logger;

    internal IndexCalculationRunner(
        IIndexCalculationStore store,
        IEnumerable<IIndexDirectValueProvider> directValueProviders,
        ICacheInvalidationEventWriter cacheInvalidationEventWriter,
        IConfiguration configuration,
        IOptions<IndexCalculationJobOptions> options,
        ILogger<IndexCalculationRunner> logger)
    {
        ArgumentNullException.ThrowIfNull(directValueProviders);
        this.store = store;
        this.directValueProviders = [.. directValueProviders];
        this.cacheInvalidationEventWriter = cacheInvalidationEventWriter;
        this.configuration = configuration;
        this.options = options;
        this.logger = logger;
    }

    public async Task<IndexCalculationSummary> CalculateAsync(DateTime asOfUtc, CancellationToken cancellationToken)
    {
        var asOf = asOfUtc.Kind == DateTimeKind.Local ? asOfUtc.ToUniversalTime() : DateTime.SpecifyKind(asOfUtc, DateTimeKind.Utc);
        var calculatedAtUtc = new DateTime(asOf.Ticks - (asOf.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);
        var periodStartUtc = new DateTime(asOf.Ticks - (asOf.Ticks % TimeSpan.TicksPerHour), DateTimeKind.Utc);
        var asOfDate = DateOnly.FromDateTime(asOf);
        var settings = options.Value;
        var rule = new IndexValueRule(settings.MinimumCoveragePercent, settings.DecimalPlaces, settings.MaximumCarryForwardDays);

        var outcomes = new List<IndexCalculationOutcome>();
        var changedTags = new List<string>();
        foreach (var index in await store.ReadLiveIndexesAsync(cancellationToken).ConfigureAwait(false))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var definition = IndexDefinitionOptions.Read(configuration, index.ConfigurationKey);
            var outcome = definition is { IsDirectValue: true }
                ? await CalculateDirectValueAsync(index, definition, asOf, rule, cancellationToken).ConfigureAwait(false)
                : await CalculateFromConstituentsAsync(index, asOfDate, rule, cancellationToken).ConfigureAwait(false);

            if (outcome.Kind == IndexCalculationOutcomeKind.Published)
            {
                var value = new HourlyIndexValue(index.Identifier, periodStartUtc, outcome.Value!.Value, outcome.CoveragePercent!.Value, outcome.ConstituentCount, calculatedAtUtc);
                var changed = await store.WriteHourlyValueAsync(value, cancellationToken).ConfigureAwait(false);
                if (definition is { IsDirectValue: true })
                {
                    changed |= await KeepComparableCloseAsync(index, definition, value.Value, cancellationToken).ConfigureAwait(false);
                }

                if (changed)
                {
                    changedTags.Add(CacheTags.Index(index.Identifier));
                }
            }

            LogOutcome(outcome);
            outcomes.Add(outcome);
        }

        if (changedTags.Count > 0)
        {
            await cacheInvalidationEventWriter.WriteAsync(changedTags, purgesEdge: false, cancellationToken).ConfigureAwait(false);
        }

        return new IndexCalculationSummary(periodStartUtc, outcomes);
    }

    /// <summary>
    /// The price of one constituent for <see cref="IndexValueCalculator.Calculate"/>: the reference price (fresh, <see cref="SteadyPrice"/>), else the newest
    /// daily close when it is at most <paramref name="maximumCarryForwardDays"/> old (carried), else no price.
    /// </summary>
    internal static ConstituentPrice ToConstituentPrice(ConstituentPriceRow row, DateOnly asOfDate, int maximumCarryForwardDays, decimal maximumUnconfirmedChangePercent)
    {
        ArgumentNullException.ThrowIfNull(row);

        if (row.ReferencePrice is > 0m and var price)
        {
            var steady = SteadyPrice.Of(price, row.LatestClosePrice, row.CloseBeforeLatest, maximumUnconfirmedChangePercent);
            return new ConstituentPrice(row.VariantIdentifier, row.Units, row.Weight, steady, true, 0);
        }

        if (row.LatestClosePrice is not { } close || row.LatestCloseDate is not { } closeDate)
        {
            return new ConstituentPrice(row.VariantIdentifier, row.Units, row.Weight, null, false, maximumCarryForwardDays + 1);
        }

        var age = Math.Max(0, asOfDate.DayNumber - closeDate.DayNumber);
        return age <= maximumCarryForwardDays
            ? new ConstituentPrice(row.VariantIdentifier, row.Units, row.Weight, close, false, age)
            : new ConstituentPrice(row.VariantIdentifier, row.Units, row.Weight, null, false, age);
    }

    /// <summary>A direct value is compared with its previous close only when both counted the same things (<see cref="ComparableClose"/>).</summary>
    private async Task<bool> KeepComparableCloseAsync(LiveIndexRow index, IndexDefinitionOptions definition, decimal value, CancellationToken cancellationToken)
    {
        var changed = definition.FirstCloseDate is { } firstCloseDate
            && await store.DeleteDailyClosesBeforeAsync(index.Identifier, firstCloseDate, cancellationToken).ConfigureAwait(false);
        var newestClose = await store.ReadNewestFinalCloseAsync(index.Identifier, cancellationToken).ConfigureAwait(false);
        var previousClose = ComparableClose.Of(value, newestClose, options.Value.MaximumComparableChangePercent);
        return await store.SetPreviousCloseAsync(index.Identifier, previousClose, cancellationToken).ConfigureAwait(false) || changed;
    }

    private async Task<IndexCalculationOutcome> CalculateDirectValueAsync(
        LiveIndexRow index,
        IndexDefinitionOptions definition,
        DateTime asOfUtc,
        IndexValueRule rule,
        CancellationToken cancellationToken)
    {
        var provider = directValueProviders.FirstOrDefault(candidate =>
            string.Equals(candidate.SelectionRuleName, definition.SelectionRule?.Trim(), StringComparison.Ordinal));
        if (provider is null)
        {
            LogNoProvider(logger, index.Slug, definition.SelectionRule);
            return new IndexCalculationOutcome(index.Identifier, index.Slug, IndexCalculationOutcomeKind.Skipped, null, null, 0);
        }

        var value = await provider.GetValueAsync(index.Identifier, asOfUtc, cancellationToken).ConfigureAwait(false);
        if (value is not { } directValue)
        {
            return new IndexCalculationOutcome(index.Identifier, index.Slug, IndexCalculationOutcomeKind.NoDirectValue, null, null, 0);
        }

        // Rounded as IndexValueCalculator rounds a value (PROD-3); a direct value has no constituents, so its coverage is 100.
        var rounded = Math.Round(directValue, rule.DecimalPlaces, MidpointRounding.AwayFromZero);
        return new IndexCalculationOutcome(index.Identifier, index.Slug, IndexCalculationOutcomeKind.Published, rounded, 100m, 0);
    }

    private async Task<IndexCalculationOutcome> CalculateFromConstituentsAsync(
        LiveIndexRow index,
        DateOnly asOfDate,
        IndexValueRule rule,
        CancellationToken cancellationToken)
    {
        var rows = await store.ReadConstituentPricesAsync(index.Identifier, asOfDate, cancellationToken).ConfigureAwait(false);
        if (rows.Count == 0)
        {
            return new IndexCalculationOutcome(index.Identifier, index.Slug, IndexCalculationOutcomeKind.Skipped, null, null, 0);
        }

        var prices = rows.Select(row => ToConstituentPrice(row, asOfDate, rule.MaximumCarryForwardDays, options.Value.MaximumUnconfirmedChangePercent)).ToList();
        var result = IndexValueCalculator.Calculate(prices, index.Divisor, rule);
        if (result.Value is { } value)
        {
            return new IndexCalculationOutcome(index.Identifier, index.Slug, IndexCalculationOutcomeKind.Published, value, result.CoveragePercent, result.ConstituentCount);
        }

        var kind = result.CoveragePercent < rule.MinimumCoveragePercent
            ? IndexCalculationOutcomeKind.CoverageTooLow
            : IndexCalculationOutcomeKind.MissingPrice;
        return new IndexCalculationOutcome(index.Identifier, index.Slug, kind, null, result.CoveragePercent, result.ConstituentCount);
    }

    private void LogOutcome(IndexCalculationOutcome outcome)
    {
        switch (outcome.Kind)
        {
            case IndexCalculationOutcomeKind.Published:
                LogPublished(logger, outcome.Slug, outcome.Value, outcome.CoveragePercent, outcome.ConstituentCount);
                break;
            case IndexCalculationOutcomeKind.CoverageTooLow:
                LogCoverageTooLow(logger, outcome.Slug, outcome.CoveragePercent, options.Value.MinimumCoveragePercent, outcome.ConstituentCount);
                break;
            case IndexCalculationOutcomeKind.MissingPrice:
                LogMissingPrice(logger, outcome.Slug, outcome.CoveragePercent, options.Value.MaximumCarryForwardDays);
                break;
            case IndexCalculationOutcomeKind.NoDirectValue:
                LogNoDirectValue(logger, outcome.Slug);
                break;
            default:
                LogSkipped(logger, outcome.Slug);
                break;
        }
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Index {IndexSlug}: value {Value}, coverage {CoveragePercent} percent, {ConstituentCount} constituents.")]
    private static partial void LogPublished(ILogger logger, string indexSlug, decimal? value, decimal? coveragePercent, short constituentCount);

    [LoggerMessage(EventId = 2, Level = LogLevel.Warning, Message = "Index {IndexSlug}: coverage {CoveragePercent} percent is below {MinimumCoveragePercent} percent of {ConstituentCount} constituents; the value is not published.")]
    private static partial void LogCoverageTooLow(ILogger logger, string indexSlug, decimal? coveragePercent, int minimumCoveragePercent, short constituentCount);

    [LoggerMessage(EventId = 3, Level = LogLevel.Warning, Message = "Index {IndexSlug}: a constituent has neither a reference price nor a daily close of the last {MaximumCarryForwardDays} days (coverage {CoveragePercent} percent); the value is not published.")]
    private static partial void LogMissingPrice(ILogger logger, string indexSlug, decimal? coveragePercent, int maximumCarryForwardDays);

    [LoggerMessage(EventId = 4, Level = LogLevel.Warning, Message = "Index {IndexSlug}: the direct value provider returned no value; the value is not published.")]
    private static partial void LogNoDirectValue(ILogger logger, string indexSlug);

    [LoggerMessage(EventId = 5, Level = LogLevel.Information, Message = "Index {IndexSlug}: no current constituents and no direct value provider; skipped.")]
    private static partial void LogSkipped(ILogger logger, string indexSlug);

    [LoggerMessage(EventId = 6, Level = LogLevel.Warning, Message = "Index {IndexSlug}: no direct value provider is registered for the selection rule '{SelectionRule}'.")]
    private static partial void LogNoProvider(ILogger logger, string indexSlug, string? selectionRule);
}
