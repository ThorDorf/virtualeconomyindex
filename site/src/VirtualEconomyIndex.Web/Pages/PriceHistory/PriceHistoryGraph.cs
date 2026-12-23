using System.Globalization;
using VirtualEconomyIndex.Web.Pages.PriceHistory.Analysis;

namespace VirtualEconomyIndex.Web.Pages.PriceHistory;

/// <summary>The line of a series as the points of an SVG shape that is stretched to its box. The script draws the same.</summary>
public static class PriceHistoryGraph
{
    public const int Width = 1000;

    public const int Height = 300;

    /// <summary>The free space above the highest and below the lowest value.</summary>
    private const int Margin = 12;

    public static string Points(PriceSeries series, int firstWeek)
    {
        ArgumentNullException.ThrowIfNull(series);
        var values = Enumerable.Range(firstWeek, series.LastWeek - firstWeek + 1).Select(series.At).ToList();
        var (low, high) = (values.Min(), values.Max());
        return string.Join(' ', values.Select((value, index) => string.Create(
            CultureInfo.InvariantCulture,
            $"{(double)Width * index / Math.Max(1, values.Count - 1):0.#},{(high == low ? Height / 2d : Margin + ((high - value) / (high - low) * (Height - (2 * Margin)))):0.#}")));
    }
}
