namespace VirtualEconomyIndex.Web.Features.PublicData.ChartSeries;

/// <summary>The span a response covers: from midnight <c>days</c> days before today to now, in Coordinated Universal Time.</summary>
public readonly record struct ChartSeriesWindow(DateTime FromUtc, DateTime ToUtc, DateOnly FirstDay)
{
    public static ChartSeriesWindow Create(DateTime nowUtc, int days)
    {
        var today = DateOnly.FromDateTime(nowUtc);
        var firstDay = today.AddDays(-days);
        return new ChartSeriesWindow(firstDay.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc), nowUtc, firstDay);
    }

    /// <summary>Drops every point older than the first day, so that no response holds more history than the free plan.</summary>
    public IReadOnlyList<ChartSeriesPoint> Clip(IEnumerable<ChartSeriesPoint> points)
    {
        var first = FirstDay;
        return points.Where(point => point.Time >= first).OrderBy(point => point.Time).ToList();
    }
}
