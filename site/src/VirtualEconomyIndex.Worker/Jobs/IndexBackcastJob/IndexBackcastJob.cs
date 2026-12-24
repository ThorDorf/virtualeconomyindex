using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;
using VirtualEconomyIndex.Worker.Jobs.IndexDailyCloseJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.IndexBackcastJob;

/// <summary>
/// Gives every <c>Live</c> index final <c>Daily</c> values for the days before its first one (task ING-067, decision DATA-10), from
/// the daily closes of either history basis. The value of a past day is what the constituents of the index's first constitution
/// were worth on it, by the calculator and the price rule of the daily close (<see cref="IndexValueCalculator"/>,
/// <see cref="IndexDailyCloseRules.ToConstituentPrice"/>). It works backwards from the first stored day and stops where a
/// constituent has no price yet, so a later run goes on from there when more history has been imported. Stored values are
/// not changed, except in the first days after the constitution: the imported prices are scaled to our first closes, and those
/// become final a day later, so until then every run writes the past again. An index without constituents (<c>DirectValue</c>) has no past value to calculate and is passed.
/// </summary>
public sealed partial class IndexBackcastJob(
    IIndexBackcastStore store,
    ICacheInvalidationEventWriter cacheInvalidationEventWriter,
    IOptions<IndexBackcastJobOptions> options,
    IOptions<IndexCalculationJobOptions> indexOptions,
    IConfiguration configuration,
    TimeProvider timeProvider,
    ILogger<IndexBackcastJob> logger) : IBackgroundJob
{
    /// <summary>How far the stored weights of a complete constitution may be from 1: they are rounded to 10 decimals each.</summary>
    private const decimal WeightSumTolerance = 0.0001m;

    public string Name => nameof(IndexBackcastJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var writtenCount = 0;
        var details = new List<string>();
        foreach (var index in await store.ReadIndexesAsync(ParsePosition(context.SavedState), cancellationToken))
        {
            if (IndexDefinitionOptions.Read(configuration, index.Slug) is { HasNoPastLine: true })
            {
                continue;
            }

            var (count, isComplete) = await BackcastAsync(index, context.DeadlineUtc, cancellationToken);
            if (count > 0)
            {
                await cacheInvalidationEventWriter.WriteAsync([CacheTags.Index(index.Identifier)], purgesEdge: true, cancellationToken);
            }

            writtenCount += count;
            details.Add(string.Create(CultureInfo.InvariantCulture, $"{index.Slug} {count}"));
            if (!isComplete)
            {
                return JobStepResult.Continue(
                    index.Identifier.ToString(CultureInfo.InvariantCulture), writtenCount, 0, null, $"Days written: {string.Join(", ", details)}; not finished.");
            }
        }

        return JobStepResult.Completed(writtenCount, 0, details.Count == 0 ? "No live index." : $"Days written: {string.Join(", ", details)}.");
    }

    private async Task<(int WrittenCount, bool IsComplete)> BackcastAsync(BackcastIndex index, DateTime deadlineUtc, CancellationToken cancellationToken)
    {
        var constituents = await store.ReadFirstConstituentsAsync(index.Identifier, cancellationToken);
        if (constituents.Count == 0)
        {
            return (0, true);
        }

        // Before the first daily close is written, the last day of the backcast is the day the index was constituted at.
        var constitutionDay = constituents[0].EffectiveFromDate.AddDays(-1);
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var isSettling = today <= constitutionDay.AddDays(options.Value.SettlingDays);
        var lastDay = isSettling ? constitutionDay : index.FirstDailyDay?.AddDays(-1) ?? constitutionDay;
        var oldestDay = today.AddDays(-options.Value.MaximumDays);
        if (lastDay < oldestDay)
        {
            return (0, true);
        }

        if (await ReadBasketAsync(index, constituents, constitutionDay, cancellationToken) is not { } basket)
        {
            LogNoFirstBasket(index.Slug, constitutionDay);
            return (0, true);
        }

        var settings = indexOptions.Value;
        var rule = new IndexValueRule(settings.MinimumCoveragePercent, settings.DecimalPlaces, settings.MaximumCarryForwardDays);
        var writtenCount = 0;
        while (lastDay >= oldestDay)
        {
            var firstDay = lastDay.AddDays(1 - options.Value.DaysPerBatch);
            firstDay = firstDay < oldestDay ? oldestDay : firstDay;
            var (values, reachedStart) = Calculate(
                basket, await store.ReadClosesAsync(basket.VariantIdentifiers, firstDay, lastDay, cancellationToken), firstDay, lastDay, rule, settings.MaximumUnconfirmedChangePercent);
            await store.InsertAsync(index.Identifier, values, constitutionDay, cancellationToken);
            writtenCount += values.Count;
            lastDay = firstDay.AddDays(-1);

            // A batch without a value would be read again by the next step, which starts at the first stored day.
            if (reachedStart || values.Count == 0)
            {
                break;
            }

            // A run that writes the past again starts at its newest day, so it is not split: it is a few statements per index.
            if (!isSettling && lastDay >= oldestDay && timeProvider.GetUtcNow().UtcDateTime >= deadlineUtc)
            {
                return (writtenCount, false);
            }
        }

        LogBackcast(index.Slug, writtenCount);
        return (writtenCount, true);
    }

    /// <summary>
    /// The units and divisor of the first constitution. While it is still in force they are stored. After a rebalance the divisor of
    /// the index belongs to later constituents, so the constitution is repeated from its stored weights, the closes of its day
    /// and the base value, by the calculator that made it. Null when that is not possible, because constituents were removed
    /// from it (their weight was spread over the others) or a close is missing.
    /// </summary>
    private async Task<Basket?> ReadBasketAsync(
        BackcastIndex index,
        IReadOnlyList<FirstConstituent> constituents,
        DateOnly constitutionDay,
        CancellationToken cancellationToken)
    {
        if (constituents.All(constituent => constituent.IsCurrent))
        {
            return new Basket([.. constituents.Select(constituent => (constituent.VariantIdentifier, constituent.Units, constituent.Weight))], index.Divisor);
        }

        if (Math.Abs(constituents.Sum(constituent => constituent.Weight) - 1m) > WeightSumTolerance)
        {
            return null;
        }

        var closes = (await store.ReadClosesAsync(
                [.. constituents.Select(constituent => constituent.VariantIdentifier)], constitutionDay, constitutionDay, cancellationToken))
            .GroupBy(close => close.VariantIdentifier, (variantIdentifier, group) => (VariantIdentifier: variantIdentifier, Closes: group.OrderByDescending(close => close.PriceDate).ToList()))
            .Where(variant => variant.Closes[0].PriceDate == constitutionDay)
            .ToDictionary(
                variant => variant.VariantIdentifier,
                variant => SteadyPrice.Of(
                    variant.Closes[0].ClosePrice,
                    variant.Closes.ElementAtOrDefault(1)?.ClosePrice,
                    variant.Closes.ElementAtOrDefault(2)?.ClosePrice,
                    indexOptions.Value.MaximumUnconfirmedChangePercent));
        if (closes.Count < constituents.Count)
        {
            return null;
        }

        var constitution = IndexWeightingCalculator.Rebalance(
            [.. constituents.Select(constituent => new WeightingCandidate(constituent.VariantIdentifier, constituent.Weight, closes[constituent.VariantIdentifier]))],
            [.. constituents.Select(constituent => constituent.Weight)],
            index.BaseValue);
        return new Basket([.. constitution.Constituents.Select(constituent => (constituent.VariantIdentifier, constituent.Units, constituent.Weight))], constitution.Divisor);
    }

    /// <summary>The values from <paramref name="lastDay"/> back to <paramref name="firstDay"/>, or to the last day on which every constituent has a price.</summary>
    private static (List<BackcastIndexValue> Values, bool ReachedStart) Calculate(
        Basket basket,
        IReadOnlyList<VariantClose> closes,
        DateOnly firstDay,
        DateOnly lastDay,
        IndexValueRule rule,
        decimal maximumUnconfirmedChangePercent)
    {
        var closesByVariant = closes
            .GroupBy(close => close.VariantIdentifier)
            .ToDictionary(group => group.Key, group => new Stack<VariantClose>(group.OrderBy(close => close.PriceDate)));
        var values = new List<BackcastIndexValue>();
        for (var day = lastDay; day >= firstDay; day = day.AddDays(-1))
        {
            var prices = new List<ConstituentPrice>(basket.Constituents.Count);
            foreach (var (variantIdentifier, units, weight) in basket.Constituents)
            {
                // The top of the stack is the newest close on or before the day, because the days run backwards.
                closesByVariant.TryGetValue(variantIdentifier, out var remaining);
                while (remaining is { Count: > 0 } && remaining.Peek().PriceDate > day)
                {
                    remaining.Pop();
                }

                var newest = remaining?.Take(3).ToArray() ?? [];
                prices.Add(IndexDailyCloseRules.ToConstituentPrice(
                    new ConstituentCloseRow(
                        variantIdentifier, day, units, weight, 0,
                        newest.ElementAtOrDefault(0)?.ClosePrice, newest.ElementAtOrDefault(0)?.PriceDate,
                        newest.ElementAtOrDefault(1)?.ClosePrice, newest.ElementAtOrDefault(2)?.ClosePrice),
                    day,
                    maximumUnconfirmedChangePercent));
            }

            if (prices.Any(price => price.Price is null))
            {
                return (values, true);
            }

            var result = IndexValueCalculator.Calculate(prices, basket.Divisor, rule);
            if (result.Value is { } value)
            {
                values.Add(new BackcastIndexValue(day, value, result.CoveragePercent, result.ConstituentCount));
            }
        }

        return (values, false);
    }

    /// <summary>The index to go on with; 0 at the start of a run. Unreadable state is an error, not a silent restart.</summary>
    private static short ParsePosition(string? savedState)
    {
        if (string.IsNullOrWhiteSpace(savedState))
        {
            return 0;
        }

        return short.TryParse(savedState, NumberStyles.None, CultureInfo.InvariantCulture, out var position)
            ? position
            : throw new InvalidOperationException("The saved state of IndexBackcastJob is not an index identifier.");
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Index {IndexSlug}: {WrittenCount} backcast days written.")]
    private partial void LogBackcast(string indexSlug, int writtenCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Index {IndexSlug}: no backcast, because the constituents and divisor of its constitution on {ConstitutionDay:yyyy-MM-dd} cannot be restored.")]
    private partial void LogNoFirstBasket(string indexSlug, DateOnly constitutionDay);

    private sealed record Basket(IReadOnlyList<(int VariantIdentifier, decimal Units, decimal Weight)> Constituents, decimal Divisor)
    {
        public IReadOnlyList<int> VariantIdentifiers { get; } = [.. Constituents.Select(constituent => constituent.VariantIdentifier)];
    }
}
