using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.PriceChart;
using VirtualEconomyIndex.Web.Features.PublicData.ChartSeries;

namespace VirtualEconomyIndex.Web.Pages.Items.PriceHistory;

/// <summary>One range a visitor can choose on a price graph.</summary>
/// <param name="Range">The range its link asks for.</param>
/// <param name="Months">The months the prices fill when that is less than the range, or null when they fill it.</param>
public sealed record OfferedRange(ChartRange Range, int? Months);

/// <summary>
/// The ranges of the graph on the page of an item or a case (decision MON-1): up to a year, and none longer than the prices
/// reach. Only our own pages use them; the chart series endpoint and the embeds keep <see cref="ChartSeriesRange"/>.
/// </summary>
public static class ItemHistoryRanges
{
    public const int MonthsOfYear = 12;

    private const int DaysOfYear = 365;
    private const int DaysOfMonth = 30;
    private const int MonthsOfDefaultRange = 3;

    /// <summary>The number of days the graph draws for <paramref name="range"/>, or false for a range that is not free. Beside the graph of 24 hours stand the closes of the week.</summary>
    public static bool TryGetDays(ChartRange range, int maximumDays, out int days)
    {
        if (range == ChartRange.OneYear)
        {
            days = maximumDays;
            return true;
        }

        return ChartSeriesRange.TryGetDays(ChartRangeLinks.Value(range == ChartRange.OneDay ? ChartRange.SevenDays : range), out days);
    }

    /// <summary>How many days before the end of <paramref name="window"/> the prices begin; 0 without a price.</summary>
    public static int ReachDays(DateOnly? firstDay, ChartSeriesWindow window) =>
        firstDay is { } day ? Math.Max(0, DateOnly.FromDateTime(window.ToUtc).DayNumber - day.DayNumber) : 0;

    /// <summary>The whole months in <paramref name="reachDays"/>; a history may start <paramref name="allowedMissingDays"/> late.</summary>
    public static int Months(int reachDays, int allowedMissingDays) => (reachDays + allowedMissingDays) switch
    {
        // Twelve months of 30 days are not a year yet.
        >= DaysOfYear => MonthsOfYear,
        var days => Math.Min(days / DaysOfMonth, MonthsOfYear - 1),
    };

    /// <summary>The ranges for prices that reach <paramref name="reachDays"/> back, the shortest first; the last one shows all of them. <paramref name="hasLastDay"/> adds the last 24 hours.</summary>
    public static IReadOnlyList<OfferedRange> Offered(int reachDays, int allowedMissingDays, bool hasLastDay = false)
    {
        var months = Months(reachDays, allowedMissingDays);
        var offered = new List<OfferedRange> { new(ChartRange.SevenDays, null) };
        if (months >= 1)
        {
            offered.Add(new(ChartRange.ThirtyDays, null));
        }

        if (months > 1)
        {
            offered.Add(new(ChartRange.NinetyDays, months < MonthsOfDefaultRange ? months : null));
        }

        if (months > MonthsOfDefaultRange)
        {
            offered.Add(new(ChartRange.OneYear, months < MonthsOfYear ? months : null));
        }

        // A young history has nothing to choose from, and a day alone does not change that.
        if (hasLastDay && offered.Count > 1)
        {
            offered.Insert(0, new(ChartRange.OneDay, null));
        }

        return offered;
    }

    /// <summary>The offered range that stands for <paramref name="asked"/>: itself, or the longest one when the prices do not reach that far. A day without a move of its own shows the week.</summary>
    public static ChartRange Shown(IReadOnlyList<OfferedRange> offered, ChartRange asked)
    {
        ArgumentNullException.ThrowIfNull(offered);
        return offered.Any(candidate => candidate.Range == asked) ? asked : asked == ChartRange.OneDay ? ChartRange.SevenDays : offered[^1].Range;
    }
}
