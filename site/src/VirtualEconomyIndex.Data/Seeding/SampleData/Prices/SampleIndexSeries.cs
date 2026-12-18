using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>
/// Builds the constituents and values of one sample index. Units make the index worth its base value at the close of the
/// base date (divisor 1): <c>units = weight × base value ÷ reference price</c>. The value at any moment is
/// <c>Σ units × reference price</c>. An index with pinned latest figures gets a smooth correction (constant growth in
/// between) so that its previous close and current value equal the pinned numbers while the base value stays 1,000.
/// </summary>
internal static class SampleIndexSeries
{
    public const decimal Divisor = 1m;

    private const int WeightDecimals = 10;
    private const int UnitDecimals = 10;
    private const int ValueDecimals = 2;

    public static SampleIndexOutput Build(SampleIndexPlan plan, SampleTimeline timeline)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(timeline);

        var count = plan.Constituents.Count;
        var weight = Math.Round(1m / count, WeightDecimals, MidpointRounding.AwayFromZero);
        var baseClose = SampleTimeline.Midnight(plan.BaseDate.AddDays(1));
        var previousCloseTime = SampleTimeline.Midnight(timeline.Today);

        var constituents = new List<IndexConstituent>(count);
        for (var position = 0; position < count; position++)
        {
            var market = plan.Constituents[position];
            constituents.Add(new IndexConstituent
            {
                IndexIdentifier = plan.IndexIdentifier,
                EffectiveFromDate = plan.BaseDate,
                VariantIdentifier = market.VariantIdentifier,
                EffectiveToDate = null,
                Units = Math.Round(weight * plan.BaseValue / Divisor / market.ReferencePriceAt(baseClose), UnitDecimals, MidpointRounding.AwayFromZero),
                Weight = weight,
                Position = (short)(position + 1),
            });
        }

        decimal Raw(DateTime time) => constituents
            .Zip(plan.Constituents, (constituent, market) => constituent.Units * market.ReferencePriceAt(time))
            .Sum() / Divisor;

        var correction = CreateCorrection(plan, timeline, baseClose, previousCloseTime, Raw);
        decimal ValueAt(DateTime time) => Math.Round(Raw(time) * correction(time), ValueDecimals, MidpointRounding.AwayFromZero);

        var values = new List<IndexValue>();
        var previousClose = plan.BaseValue;
        for (var date = plan.BaseDate; date < timeline.Today; date = date.AddDays(1))
        {
            var close = date == plan.BaseDate ? plan.BaseValue : ValueAt(SampleTimeline.Midnight(date.AddDays(1)));
            if (date.AddDays(1) == timeline.Today && plan.PinnedPreviousCloseValue is { } pinnedClose)
            {
                close = pinnedClose;
            }

            values.Add(new IndexValue
            {
                IndexIdentifier = plan.IndexIdentifier,
                Granularity = IndexValueGranularity.Daily,
                PeriodStartUtc = SampleTimeline.Midnight(date),
                Value = close,
                OpenValue = previousClose,
                HighValue = Math.Max(previousClose, close),
                LowValue = Math.Min(previousClose, close),
                CoveragePercent = 100m,
                ConstituentCount = (short)count,
                IsFinal = true,
            });
            previousClose = close;
        }

        var current = 0m;
        for (var hour = PricesSampleSettings.HourlySnapshotCount - 1; hour >= 0; hour--)
        {
            var time = timeline.NowHour.AddHours(-hour);
            current = hour == 0 && plan.PinnedCurrentValue is { } pinnedCurrent ? pinnedCurrent : ValueAt(time);
            values.Add(new IndexValue
            {
                IndexIdentifier = plan.IndexIdentifier,
                Granularity = IndexValueGranularity.Hourly,
                PeriodStartUtc = time,
                Value = current,
                CoveragePercent = 100m,
                ConstituentCount = (short)count,
                IsFinal = false,
            });
        }

        return new SampleIndexOutput(constituents, values, current, previousClose);
    }

    private static Func<DateTime, decimal> CreateCorrection(
        SampleIndexPlan plan,
        SampleTimeline timeline,
        DateTime baseClose,
        DateTime previousCloseTime,
        Func<DateTime, decimal> raw)
    {
        if (plan.PinnedPreviousCloseValue is not { } pinnedClose || plan.PinnedCurrentValue is not { } pinnedCurrent)
        {
            return _ => 1m;
        }

        var logarithmAtClose = Math.Log((double)(pinnedClose / raw(previousCloseTime)));
        var logarithmNow = Math.Log((double)(pinnedCurrent / raw(timeline.NowHour)));
        return time =>
        {
            if (time <= baseClose)
            {
                return 1m;
            }

            if (time <= previousCloseTime)
            {
                var share = (time - baseClose).TotalSeconds / (previousCloseTime - baseClose).TotalSeconds;
                return (decimal)Math.Exp(logarithmAtClose * share);
            }

            if (timeline.NowHour <= previousCloseTime)
            {
                return (decimal)Math.Exp(logarithmAtClose);
            }

            var sinceClose = (time - previousCloseTime).TotalSeconds / (timeline.NowHour - previousCloseTime).TotalSeconds;
            return (decimal)Math.Exp(logarithmAtClose + ((logarithmNow - logarithmAtClose) * sinceClose));
        };
    }
}
