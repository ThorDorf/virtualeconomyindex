using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Worker.Jobs.DailyRollupJob;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;
using VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob.Evidence;
using VirtualEconomyIndex.Worker.Scheduling;
using PriceJob = VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob.ReferencePriceJob;

namespace VirtualEconomyIndex.Worker.Jobs.PriceDayRecoveryJob;

/// <summary>
/// Gives days on which no hourly reference price was stored their own closes again, once. HourlyRollupJob was cut off in every
/// run from 25 December 2026, so the daily closes repeated the last stored price, while the raw observations, kept for
/// <c>Retention:RawObservationDays</c>, went on. For each day the asks that stood at its end go through the same rule and evidence as
/// every reference price. The result becomes the price of the last hour of the day, and the daily closes are written again from the hours, the oldest
/// day first. A price without evidence, one that sales decide, and an hour that has a price are left as they are.
/// </summary>
public sealed class PriceDayRecoveryJob(
    IPriceDayRecoveryStore store,
    IReferencePriceStore referencePriceStore,
    PriceEvidenceFilter evidenceFilter,
    DailyRollupRecomputer dailyRollupRecomputer,
    IOptions<PriceDayRecoveryJobOptions> options,
    IOptions<ReferencePriceJobOptions> referencePriceOptions,
    TimeProvider timeProvider) : IBackgroundJob
{
    public string Name => nameof(PriceDayRecoveryJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.SavedState is null && context.PreviousSuccessStartedAtUtc is not null)
        {
            return JobStepResult.Completed(0, 0, "The days were recovered before.");
        }

        // The day that is running gets its hours from HourlyRollupJob, which works again when this job is there.
        var yesterday = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime).AddDays(-1);
        var lastDay = options.Value.LastDay!.Value < yesterday ? options.Value.LastDay.Value : yesterday;
        var state = context.SavedState is null
            ? new PriceDayRecoveryJobState(options.Value.FirstDay!.Value, 1, 0)
            : JsonSerializer.Deserialize<PriceDayRecoveryJobState>(context.SavedState)
                ?? throw new InvalidOperationException("The saved state of PriceDayRecoveryJob is empty.");

        if (state.NextVariant is { } nextVariant)
        {
            var (next, writtenCount) = await RecoverAsync(state.Day, nextVariant, context.DeadlineUtc, cancellationToken).ConfigureAwait(false);
            state = state with { NextVariant = next, WrittenCount = state.WrittenCount + writtenCount };
        }
        else
        {
            await dailyRollupRecomputer.RecomputeAsync(state.Day, state.Day, cancellationToken).ConfigureAwait(false);
            if (state.Day >= lastDay)
            {
                return JobStepResult.Completed(state.WrittenCount, 0, Summary(state));
            }

            state = state with { Day = state.Day.AddDays(1), NextVariant = 1 };
        }

        return JobStepResult.Continue(JsonSerializer.Serialize(state), state.WrittenCount, 0, lastDay.DayNumber - state.Day.DayNumber + 1, Summary(state));
    }

    /// <summary>Goes through the variants from <paramref name="firstVariant"/> until the deadline; returns the next one, or null after the last.</summary>
    private async Task<(int? NextVariant, int WrittenCount)> RecoverAsync(DateOnly day, int firstVariant, DateTime deadlineUtc, CancellationToken cancellationToken)
    {
        var settings = referencePriceOptions.Value;
        var endUtc = day.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var rule = new ReferencePriceRule(TimeSpan.FromMinutes(settings.MaximumAgeMinutes), settings.OutlierFactor, settings.TwoAskFactor, settings.MinimumMarketplaces);
        var marketplaces = await store.ReadActiveMarketplacesAsync(endUtc.AddHours(-options.Value.MarketplaceMaximumSilenceHours), endUtc, cancellationToken).ConfigureAwait(false);
        var lastVariant = await store.ReadLastVariantAsync(cancellationToken).ConfigureAwait(false);
        var writtenCount = 0;
        var first = firstVariant;
        do
        {
            var last = first + options.Value.VariantsPerStatement - 1;
            var asks = (await store.ReadAsksAtAsync(endUtc, marketplaces, first, last, cancellationToken).ConfigureAwait(false)).ToLookup(ask => ask.VariantIdentifier);
            var closes = await referencePriceStore.ReadPreviousDailyClosesAsync(first, last, day, cancellationToken).ConfigureAwait(false);
            var sales = await referencePriceStore
                .ReadSalePricesAsync(first, last, timeProvider.GetUtcNow().UtcDateTime - rule.MaximumAge, day, cancellationToken)
                .ConfigureAwait(false);
            var rows = asks
                .Select(variant => PriceJob.Calculate(variant.Key, [.. variant], rule, endUtc, closes.TryGetValue(variant.Key, out var close) ? close : null))
                .Where(row => !sales.TryGetValue(row.VariantIdentifier, out var sale) || !sale.ApplyTo(row, settings.SalePrices[sale.GameSlug]).IsFromSales)
                .ToList();
            var believable = await evidenceFilter.FilterAsync(rows, asks, closes, cancellationToken).ConfigureAwait(false);
            writtenCount += await store.InsertHourlyPricesAsync(endUtc.AddHours(-1), [.. believable.Where(row => row.Price is not null)], cancellationToken).ConfigureAwait(false);
            first = last + 1;
        }
        while (first <= lastVariant && timeProvider.GetUtcNow().UtcDateTime < deadlineUtc);

        return (first > lastVariant ? null : first, writtenCount);
    }

    private static string Summary(PriceDayRecoveryJobState state) =>
        string.Create(CultureInfo.InvariantCulture, $"Recovered {state.WrittenCount} prices, up to {state.Day:yyyy-MM-dd}.");
}
