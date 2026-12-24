using System.Globalization;
using System.Text;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Components.ChartRendering;

/// <summary>
/// Turns one to six series into the paths, ticks and last-value marker of the server-drawn chart (design document
/// sections 6.1 and 6.4). The plot is the <c>viewBox</c> 0 0 1000 300: time runs linearly by day from the earliest
/// to the latest date of all series, and values run over the <see cref="NiceScale"/> of all values. Gaps are filled
/// by <see cref="GapFiller"/> and every series is down-sampled to at most 400 points. Coordinates are printed with
/// the invariant culture and one decimal; nothing depends on the current culture.
/// </summary>
public static class SvgChartRenderer
{
    /// <summary>The width of the <c>viewBox</c>.</summary>
    public const int ViewBoxWidth = 1000;

    /// <summary>The height of the <c>viewBox</c>.</summary>
    public const int ViewBoxHeight = 300;

    /// <summary>The most series one chart draws (design document section 6.4).</summary>
    public const int MaximumSeries = 6;

    /// <summary>The lowest colour slot.</summary>
    public const int MinimumSlot = 1;

    /// <summary>The highest colour slot.</summary>
    public const int MaximumSlot = 6;

    /// <summary>The most points drawn per series (design document section 6.1).</summary>
    public const int MaximumPoints = 400;

    /// <summary>The fewest points a series needs to be drawn.</summary>
    public const int MinimumPoints = 2;

    /// <summary>The number of time labels (design document section 6.1).</summary>
    public const int TimeLabelCount = 5;

    /// <summary>A date span longer than this many days is labelled by month ("Dec 2026"), a shorter one by day ("16 Dec").</summary>
    public const int DayLabelMaximumSpanDays = 90;

    /// <summary>The value every series starts at when series of different scale are indexed (design document section 6.4).</summary>
    public const decimal IndexBase = 100m;

    /// <summary>
    /// Series are of different scale, and are indexed to 100, when the highest first value is at least this many
    /// times the lowest first value.
    /// </summary>
    public const decimal DifferentScaleRatio = 2m;

    private const decimal CentResolution = 0.01m;
    private const decimal WholeUnitResolution = 1m;
    private const decimal CompactThousandsResolution = 100m;
    private const decimal CompactMillionsResolution = 100_000m;
    private const decimal WholeUnitStart = 10_000m;
    private const decimal CompactThousandsStart = 100_000m;
    private const decimal CompactMillionsStart = 1_000_000m;
    private const decimal PercentOneDecimalStart = 1m;
    private const decimal PercentOneDecimalResolution = 0.1m;
    private const int PercentDecimals = 2;
    private const decimal Hundred = 100m;

    /// <summary>
    /// The rendering of <paramref name="series"/>. Series with fewer than two points are not drawn; when none is drawn
    /// the result is <see cref="ChartRendering.Empty"/>. One series gets a line and an area; several get lines only,
    /// indexed to 100 at their first point when their scales differ.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// There are more than six series, a slot is outside 1 to 6, two series share a slot, or a series has two points on one date.
    /// </exception>
    public static ChartRendering Render(IReadOnlyList<NamedSeries> series, ChartUnit unit, IDisplayFormatter formatter)
    {
        ArgumentNullException.ThrowIfNull(series);
        ArgumentNullException.ThrowIfNull(formatter);
        if (!Enum.IsDefined(unit))
        {
            throw new ArgumentOutOfRangeException(nameof(unit), unit, "Unknown chart unit.");
        }

        ValidateSeries(series);

        var drawn = series
            .Select(item => item with { Points = GapFiller.Fill(item.Points) })
            .Where(item => item.Points.Count >= MinimumPoints)
            .ToList();
        if (drawn.Count == 0)
        {
            return ChartRendering.Empty;
        }

        var isIndexed = HasDifferentScales(drawn);
        if (isIndexed)
        {
            drawn = drawn.Select(IndexToBase).ToList();
        }

        var allPoints = drawn.SelectMany(item => item.Points).ToList();
        var firstDay = allPoints.Min(point => point.Date.DayNumber);
        var lastDay = allPoints.Max(point => point.Date.DayNumber);
        var dataMinimum = allPoints.Min(point => point.Value);
        var dataMaximum = allPoints.Max(point => point.Value);
        var scale = NiceScale.Create(dataMinimum, dataMaximum, Resolution(unit, isIndexed, dataMinimum, dataMaximum), hasFineSteps: unit == ChartUnit.PercentChange);
        var plot = new PlotArea(firstDay, lastDay, scale.Minimum, scale.Maximum);

        var paths = drawn
            .Select(item => BuildPath(item, plot, withArea: drawn.Count == 1))
            .ToList();

        var valueTicks = scale.Ticks
            .Select(tick => new ChartTick(
                FormatValue(tick, unit, isIndexed, formatter),
                Percent(plot.Y(tick), ViewBoxHeight)))
            .ToList();

        var lastPoint = drawn[0].Points[^1];
        var lastValue = new ChartLastValue(
            FormatValue(lastPoint.Value, unit, isIndexed, formatter),
            Percent(plot.X(lastPoint.Date), ViewBoxWidth),
            Percent(plot.Y(lastPoint.Value), ViewBoxHeight));

        return new ChartRendering(paths, valueTicks, BuildTimeTicks(plot, formatter), lastValue, isIndexed);
    }

    private static void ValidateSeries(IReadOnlyList<NamedSeries> series)
    {
        if (series.Count > MaximumSeries)
        {
            throw new ArgumentException(
                $"A chart draws at most {MaximumSeries} series; {series.Count} were given.", nameof(series));
        }

        var slots = new HashSet<int>();
        foreach (var item in series)
        {
            if (item is null || item.Points is null)
            {
                throw new ArgumentException("A series or its points are null.", nameof(series));
            }

            if (item.Slot < MinimumSlot || item.Slot > MaximumSlot)
            {
                throw new ArgumentException(
                    $"The slot of series '{item.Name}' is {item.Slot}; slots run from {MinimumSlot} to {MaximumSlot}.",
                    nameof(series));
            }

            if (!slots.Add(item.Slot))
            {
                throw new ArgumentException($"Two series use slot {item.Slot}.", nameof(series));
            }
        }
    }

    private static bool HasDifferentScales(List<NamedSeries> drawn)
    {
        if (drawn.Count < 2)
        {
            return false;
        }

        var firstValues = drawn.Select(item => item.Points[0].Value).ToList();
        var smallest = firstValues.Min();
        if (smallest <= 0m)
        {
            return false;
        }

        return firstValues.Max() >= smallest * DifferentScaleRatio;
    }

    private static NamedSeries IndexToBase(NamedSeries series)
    {
        var start = series.Points[0].Value;
        var points = series.Points
            .Select(point => point with { Value = point.Value / start * IndexBase })
            .ToList();
        return series with { Points = points };
    }

    /// <summary>
    /// The smallest tick step whose labels stay distinct at the precision the unit prints (design document section 5),
    /// read from the largest absolute value.
    /// </summary>
    private static decimal Resolution(ChartUnit unit, bool isIndexed, decimal dataMinimum, decimal dataMaximum)
    {
        if (isIndexed || unit == ChartUnit.IndexPoints)
        {
            return CentResolution;
        }

        var largest = Math.Max(Math.Abs(dataMinimum), Math.Abs(dataMaximum));
        if (unit is ChartUnit.Percent or ChartUnit.PercentChange)
        {
            return unit == ChartUnit.PercentChange || largest >= PercentOneDecimalStart ? PercentOneDecimalResolution : CentResolution;
        }

        if (largest >= CompactMillionsStart)
        {
            return CompactMillionsResolution;
        }

        if (largest >= CompactThousandsStart)
        {
            return CompactThousandsResolution;
        }

        if (largest >= WholeUnitStart)
        {
            return WholeUnitResolution;
        }

        return largest >= CentResolution ? CentResolution : 0m;
    }

    private static ChartSeriesPath BuildPath(NamedSeries series, PlotArea plot, bool withArea)
    {
        var points = LargestTriangleThreeBuckets.Downsample(series.Points, MaximumPoints);
        var line = new StringBuilder();
        for (var index = 0; index < points.Count; index++)
        {
            line.Append(index == 0 ? 'M' : 'L')
                .Append(Coordinate(plot.X(points[index].Date)))
                .Append(',')
                .Append(Coordinate(plot.Y(points[index].Value)));
        }

        string? area = null;
        if (withArea)
        {
            var bottom = Coordinate(ViewBoxHeight);
            area = line.ToString()
                + "L" + Coordinate(plot.X(points[^1].Date)) + "," + bottom
                + "L" + Coordinate(plot.X(points[0].Date)) + "," + bottom
                + "Z";
        }

        return new ChartSeriesPath(line.ToString(), area, series.Slot);
    }

    /// <summary>
    /// Five labels at 0, 25, 50, 75 and 100 percent of the date span, each at the whole day nearest to its share;
    /// labels that would repeat (a span of fewer than four days, or two dates in one month) are left out.
    /// </summary>
    private static List<ChartTick> BuildTimeTicks(PlotArea plot, IDisplayFormatter formatter)
    {
        var span = plot.LastDay - plot.FirstDay;
        var byMonth = span > DayLabelMaximumSpanDays;
        var ticks = new List<ChartTick>(TimeLabelCount);
        var labels = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < TimeLabelCount; index++)
        {
            var offset = (int)Math.Round(
                (decimal)span * index / (TimeLabelCount - 1), MidpointRounding.AwayFromZero);
            var date = DateOnly.FromDayNumber(plot.FirstDay + offset);
            var moment = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            var label = byMonth ? formatter.FormatAxisMonth(moment) : formatter.FormatAxisDate(moment);
            if (labels.Add(label))
            {
                ticks.Add(new ChartTick(label, Percent(plot.X(date), ViewBoxWidth)));
            }
        }

        return ticks;
    }

    private static string FormatValue(decimal value, ChartUnit unit, bool isIndexed, IDisplayFormatter formatter)
    {
        if (isIndexed)
        {
            return formatter.FormatIndexValue(value);
        }

        return unit switch
        {
            ChartUnit.Currency => formatter.FormatCompactPrice(value),
            ChartUnit.IndexPoints => formatter.FormatIndexValue(value),
            ChartUnit.Percent => formatter.FormatSharePercent(value),
            ChartUnit.PercentChange => formatter.FormatChangePercent(value),
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "Unknown chart unit."),
        };
    }

    private static string Coordinate(decimal value)
    {
        var rounded = Math.Round(value, 1, MidpointRounding.AwayFromZero);
        if (rounded == 0m)
        {
            rounded = 0m;
        }

        return rounded.ToString("0.0", CultureInfo.InvariantCulture);
    }

    private static decimal Percent(decimal coordinate, int length) =>
        Math.Round(coordinate * Hundred / length, PercentDecimals, MidpointRounding.AwayFromZero);

    private sealed record PlotArea(int FirstDay, int LastDay, decimal Minimum, decimal Maximum)
    {
        public decimal X(DateOnly date) =>
            (decimal)(date.DayNumber - FirstDay) * ViewBoxWidth / (LastDay - FirstDay);

        public decimal Y(decimal value) => (Maximum - value) * ViewBoxHeight / (Maximum - Minimum);
    }
}
