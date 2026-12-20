using System.Globalization;
using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Tests.Components.ChartRendering;

/// <summary>Builds daily chart points for the chart rendering tests.</summary>
internal static class ChartSeriesFactory
{
    public static readonly DateOnly FirstDate = new(2026, 12, 1);

    /// <summary>One point per day from <paramref name="start"/> (or 1 Dec 2026), with the values as invariant text.</summary>
    public static List<ChartPoint> Daily(DateOnly? start, params string[] values) =>
        values
            .Select((value, index) => new ChartPoint(
                (start ?? FirstDate).AddDays(index),
                decimal.Parse(value, CultureInfo.InvariantCulture)))
            .ToList();

    public static List<ChartPoint> Daily(params string[] values) => Daily(null, values);

    /// <summary><paramref name="count"/> daily points whose values follow <paramref name="value"/>.</summary>
    public static List<ChartPoint> Generated(int count, Func<int, decimal> value, DateOnly? start = null) =>
        Enumerable.Range(0, count)
            .Select(index => new ChartPoint((start ?? FirstDate).AddDays(index), value(index)))
            .ToList();
}
