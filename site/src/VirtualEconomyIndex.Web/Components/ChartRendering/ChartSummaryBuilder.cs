using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Components.ChartRendering;

/// <summary>
/// The summary sentence of a chart (design document section 6.5), printed under the chart and used as the
/// <c>aria-label</c> of the plot: "{Subject}: {last value}, {up|down} {change} over {range}, range {low} to {high}.
/// Source: {source}." The change is from the first to the last point; a change that rounds to 0.0 percent says
/// "unchanged", and a series that starts at zero, whose change has no percentage, leaves the change out.
/// </summary>
public sealed class ChartSummaryBuilder
{
    private const decimal Hundred = 100m;

    private readonly IStringLocalizer<ChartSummaryBuilder> localizer;

    public ChartSummaryBuilder(IStringLocalizer<ChartSummaryBuilder> localizer)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        this.localizer = localizer;
    }

    /// <summary>The sentence for <paramref name="points"/>, which are the closes of the chart's range in any order.</summary>
    /// <exception cref="ArgumentException">There are fewer than two points; the chart shows its empty state instead.</exception>
    public string Build(
        string subject,
        IReadOnlyList<ChartPoint> points,
        ChartUnit unit,
        ChartRange range,
        string source,
        IDisplayFormatter formatter)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        ArgumentNullException.ThrowIfNull(points);
        ArgumentException.ThrowIfNullOrWhiteSpace(source);
        ArgumentNullException.ThrowIfNull(formatter);
        if (points.Count < SvgChartRenderer.MinimumPoints)
        {
            throw new ArgumentException(
                $"A summary needs at least {SvgChartRenderer.MinimumPoints} points; {points.Count} were given.",
                nameof(points));
        }

        var ordered = points.OrderBy(point => point.Date).ToList();
        var first = ordered[0].Value;
        var last = ordered[^1].Value;
        var lastText = FormatValue(last, unit, formatter);
        if (unit == ChartUnit.IndexPoints)
        {
            lastText = localizer["IndexPointsValue", lastText].Value;
        }

        var rangeText = localizer[RangeKey(range)].Value;
        var low = FormatValue(ordered.Min(point => point.Value), unit, formatter);
        var high = FormatValue(ordered.Max(point => point.Value), unit, formatter);

        decimal? changePercent = first == 0m ? null : (last - first) / Math.Abs(first) * Hundred;
        var templateKey = formatter.GetChangeDirection(changePercent) switch
        {
            ChangeDirection.Gain => "SummaryUp",
            ChangeDirection.Loss => "SummaryDown",
            ChangeDirection.Neutral => "SummaryUnchanged",
            _ => "SummaryWithoutChange",
        };
        var changeText = changePercent is null
            ? string.Empty
            : formatter.FormatChangePercent(Math.Abs(changePercent.Value)).Replace("+", string.Empty, StringComparison.Ordinal);

        return localizer[templateKey, subject, lastText, changeText, rangeText, low, high, source].Value;
    }

    private static string RangeKey(ChartRange range) => range switch
    {
        ChartRange.SevenDays => "RangeSevenDays",
        ChartRange.ThirtyDays => "RangeThirtyDays",
        ChartRange.NinetyDays => "RangeNinetyDays",
        ChartRange.OneYear => "RangeOneYear",
        ChartRange.All => "RangeAll",
        _ => throw new ArgumentOutOfRangeException(nameof(range), range, "Unknown chart range."),
    };

    private static string FormatValue(decimal value, ChartUnit unit, IDisplayFormatter formatter) => unit switch
    {
        ChartUnit.Currency => formatter.FormatPrice(value),
        ChartUnit.IndexPoints => formatter.FormatIndexValue(value),
        ChartUnit.Percent => formatter.FormatSharePercent(value),
        ChartUnit.PercentChange => formatter.FormatChangePercent(value),
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "Unknown chart unit."),
    };
}
