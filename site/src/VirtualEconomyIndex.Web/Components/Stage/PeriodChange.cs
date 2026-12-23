using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Components.Stage;

/// <summary>
/// The change over the period a line draws. Beside a line it is the change to print: the change of the last day can point the
/// other way than the line does.
/// </summary>
/// <param name="Percent">The change from the first to the last day.</param>
/// <param name="Days">The length of the period in days.</param>
public sealed record PeriodChange(decimal Percent, int Days)
{
    /// <summary>The ranges a visitor can choose. A line may start a day late, which does not make "89 days" of 90.</summary>
    private static readonly int[] KnownPeriods = [7, 30, 90, 365];

    /// <summary>A line over fewer days is one stroke that tells nothing, so a stage draws none and names no change.</summary>
    private const int MinimumDays = 6;

    /// <summary>True when <paramref name="points"/>, oldest first, cover enough days for the line of a stage.</summary>
    public static bool IsLine(IReadOnlyList<ChartPoint>? points) =>
        points is { Count: >= SvgChartRenderer.MinimumPoints } && points[^1].Date.DayNumber - points[0].Date.DayNumber >= MinimumDays;

    /// <summary>The change over <paramref name="points"/>, oldest first, or null when they draw no line.</summary>
    public static PeriodChange? Over(IReadOnlyList<ChartPoint>? points)
    {
        if (points is null || !IsLine(points) || points[0].Value <= 0m)
        {
            return null;
        }

        var days = points[^1].Date.DayNumber - points[0].Date.DayNumber;
        var known = Array.Find(KnownPeriods, period => Math.Abs(period - days) <= 1);
        return new PeriodChange((points[^1].Value - points[0].Value) / points[0].Value * 100m, known == 0 ? days : known);
    }
}
