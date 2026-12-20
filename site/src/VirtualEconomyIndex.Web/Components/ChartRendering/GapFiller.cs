namespace VirtualEconomyIndex.Web.Components.ChartRendering;

/// <summary>
/// Fills the days without an observation between the first and the last point with the previous close, marked as
/// carried forward (design document section 6.1, "Gaps"). Filling a series that has no gap returns the same points.
/// </summary>
public static class GapFiller
{
    /// <summary>
    /// The points in date order with one point per day from the first date to the last.
    /// </summary>
    /// <exception cref="ArgumentException">Two points have the same date.</exception>
    public static IReadOnlyList<ChartPoint> Fill(IReadOnlyList<ChartPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);

        var ordered = points.OrderBy(point => point.Date).ToList();
        var filled = new List<ChartPoint>(ordered.Count);
        for (var index = 0; index < ordered.Count; index++)
        {
            var point = ordered[index] ?? throw new ArgumentException("A chart point is null.", nameof(points));
            if (index > 0)
            {
                var previous = filled[^1];
                if (point.Date == previous.Date)
                {
                    throw new ArgumentException($"Two chart points have the date {point.Date:yyyy-MM-dd}.", nameof(points));
                }

                for (var date = previous.Date.AddDays(1); date < point.Date; date = date.AddDays(1))
                {
                    filled.Add(new ChartPoint(date, previous.Value, CarriedForward: true));
                }
            }

            filled.Add(point);
        }

        return filled;
    }
}
