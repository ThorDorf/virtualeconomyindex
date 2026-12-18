using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>
/// Builds <c>container_valuation_daily</c>: the opening cost of each day is the reference close of the container plus that
/// of its key; the expected value is a random walk backwards from today's value (pinned, or a drawn share of today's cost).
/// </summary>
internal static class SampleContainerValuations
{
    private const double LowestReturnRatio = 0.60;
    private const double ReturnRatioRange = 0.35;

    /// <summary>The closes lists hold <see cref="PricesSampleSettings.HistoryDays"/> entries, oldest first, the last being today.</summary>
    public static List<ContainerValuationDaily> Build(SampleContainerPlan plan, SampleTimeline timeline, Random random)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(timeline);
        ArgumentNullException.ThrowIfNull(random);

        var days = PricesSampleSettings.ContainerValuationDays;
        var costs = new decimal[days];
        for (var offset = 0; offset < days; offset++)
        {
            var index = PricesSampleSettings.HistoryDays - days + offset;
            costs[offset] = plan.ContainerDailyCloses[index] + (plan.KeyDailyCloses?[index] ?? 0m);
        }

        var ratioDraw = random.NextDouble();
        var todayValue = plan.PinnedExpectedValue
            ?? Math.Round(costs[^1] * (decimal)(LowestReturnRatio + (ratioDraw * ReturnRatioRange)), 4, MidpointRounding.AwayFromZero);

        var rows = new List<ContainerValuationDaily>(days);
        var level = 1m;
        for (var offset = days - 1; offset >= 0; offset--)
        {
            var date = timeline.DaysAgo(days - 1 - offset);
            var expectedValue = offset == days - 1
                ? todayValue
                : Math.Round(todayValue * level, 4, MidpointRounding.AwayFromZero);
            rows.Add(new ContainerValuationDaily
            {
                ContainerIdentifier = plan.ContainerIdentifier,
                ValuationDate = date,
                ExpectedValue = expectedValue,
                OpeningCost = costs[offset],
                ReturnRatio = Math.Round(expectedValue / costs[offset], 4, MidpointRounding.AwayFromZero),
                PricedContentShare = plan.PricedContentShare,
                CalculatedAtUtc = offset == days - 1 ? timeline.SummaryConfirmedAtUtc : SampleTimeline.Midnight(date.AddDays(1)),
            });

            var draw = (decimal)((random.NextDouble() * 2d) - 1d);
            level /= 1m + (draw * PricesSampleSettings.MaximumContainerValueStep);
        }

        rows.Reverse();
        return rows;
    }
}
