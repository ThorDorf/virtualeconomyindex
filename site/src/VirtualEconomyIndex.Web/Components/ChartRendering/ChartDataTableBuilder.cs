namespace VirtualEconomyIndex.Web.Components.ChartRendering;

/// <summary>
/// The rows of the chart data table (design document sections 6.1 and 6.4): every date of all series after gaps are filled,
/// in date order, with the close of every series and whether it was carried forward. More than 90 dates are shown by the
/// week, counted back from the last one, so that the table covers the same time as the line.
/// </summary>
public static class ChartDataTableBuilder
{
    /// <summary>The most rows the table shows; the full history is an export for Plus.</summary>
    public const int MaximumRows = 90;

    private const int DaysOfWeek = 7;

    /// <summary>True when <paramref name="points"/> are too many for a row a day.</summary>
    public static bool IsByWeek(IReadOnlyList<ChartPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        // The free ranges hold today and the first day as well, so 90 days are 91 dates; those stay daily.
        return points.Count > MaximumRows + 1;
    }

    /// <exception cref="ArgumentException">There are more than six series, or a series has two points on one date.</exception>
    public static IReadOnlyList<ChartDataTableRow> Build(IReadOnlyList<NamedSeries> series)
    {
        ArgumentNullException.ThrowIfNull(series);
        if (series.Count > SvgChartRenderer.MaximumSeries)
        {
            throw new ArgumentException(
                $"A chart has at most {SvgChartRenderer.MaximumSeries} series; {series.Count} were given.",
                nameof(series));
        }

        var filled = series
            .Select(item => item?.Points is null
                ? throw new ArgumentException("A series or its points are null.", nameof(series))
                : GapFiller.Fill(item.Points).ToDictionary(point => point.Date))
            .ToList();

        var dates = filled.SelectMany(points => points.Keys).Distinct().Order().ToList();
        var isByWeek = series.Any(item => IsByWeek(item.Points));
        return dates
            .Where(date => !isByWeek || (dates[^1].DayNumber - date.DayNumber) % DaysOfWeek == 0)
            .TakeLast(MaximumRows)
            .Select(date => new ChartDataTableRow(
                date,
                filled
                    .Select(points => points.TryGetValue(date, out var point)
                        ? new ChartDataTableCell(point.Value, point.CarriedForward, point.Imported)
                        : new ChartDataTableCell(null, false))
                    .ToList()))
            .ToList();
    }
}
