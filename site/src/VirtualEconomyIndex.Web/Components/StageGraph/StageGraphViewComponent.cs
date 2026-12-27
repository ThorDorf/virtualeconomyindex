using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.SparklineRendering;
using VirtualEconomyIndex.Web.Components.Stage;

namespace VirtualEconomyIndex.Web.Components.StageGraph;

/// <summary>
/// The price line an item stands on, from edge to edge of its stage. It is decoration for assistive technology: the price, its
/// change and the data table say the same in words. The script <c>stage-graph</c> shows the price of the day under the pointer.
/// </summary>
public sealed class StageGraphViewComponent : ViewComponent
{
    private const int LineWidth = 1000;
    private const int LineHeight = 100;

    /// <summary>The empty edge the renderer leaves around the line.</summary>
    private const int RendererPadding = 2;

    /// <summary>A text this close to an edge, as a share of the width, starts or ends at its point.</summary>
    private const decimal MarkEdgeShare = 0.15m;

    /// <summary>A price below this is printed with four significant digits, so it keeps more decimals.</summary>
    private const decimal SmallPriceLimit = 0.01m;

    /// <param name="points">The daily closes, oldest first; a missing day keeps the close before it. Less than a week draws nothing. Not read when <paramref name="hours"/> is given.</param>
    /// <param name="format">How the script prints the value of a day; US dollars when null.</param>
    /// <param name="extremeText">Prints the highest and the lowest price beside their points; null leaves them out.</param>
    /// <param name="hours">One price per hour, in place of the days.</param>
    public IViewComponentResult Invoke(IReadOnlyList<ChartPoint>? points = null, StageNumberFormat? format = null, Func<decimal, string>? extremeText = null, HourlyPrices? hours = null)
    {
        if (hours is null && !PeriodChange.IsLine(points))
        {
            return Content(string.Empty);
        }

        format ??= StageNumberFormat.Dollars;

        // One close per day, so that the script finds the day of a point by counting from the first day.
        var closes = hours?.Prices ?? GapFiller.Fill(points!).Select(point => point.Value).ToList();
        var line = SparklineRenderer.Render(closes, LineWidth, LineHeight);
        if (line.IsEmpty)
        {
            return Content(string.Empty);
        }

        var viewWidth = LineWidth - 2 * RendererPadding;
        var viewHeight = LineHeight;
        var startTop = line.PolylinePoints.Split(' ', 2)[0].Split(',')[1];
        var lastTop = decimal.Parse(line.PolylinePoints[(line.PolylinePoints.LastIndexOf(',') + 1)..], CultureInfo.InvariantCulture);
        var right = RendererPadding + viewWidth;

        var model = new StageGraphViewModel(
            line.PolylinePoints,
            Text($"{line.PolylinePoints} {right},{lastTop} {right},{viewHeight} {RendererPadding},{viewHeight}"),
            Text($"{RendererPadding} 0 {viewWidth} {viewHeight}"),
            startTop,
            Percent(lastTop / viewHeight),
            hours?.FirstHourUtc.ToString("yyyy-MM-dd'T'HH:mm'Z'", CultureInfo.InvariantCulture) ?? points![0].Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            string.Join(' ', closes.Select(close => close.ToString(close < SmallPriceLimit ? "0.##########" : "0.####", CultureInfo.InvariantCulture))),
            format.Prefix,
            format.Suffix,
            format.Decimals,
            format.IsCopper,
            Marks(closes, line.PolylinePoints, extremeText),
            hours is not null);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/StageGraph/Default.cshtml", model);
    }

    /// <summary>The highest and the lowest point; none when both would carry the same text.</summary>
    private static IReadOnlyList<StageGraphMark> Marks(IReadOnlyList<decimal> closes, string linePoints, Func<decimal, string>? extremeText)
    {
        if (extremeText is null || extremeText(closes.Max()) == extremeText(closes.Min()))
        {
            return [];
        }

        var tops = linePoints.Split(' ').Select(pair => decimal.Parse(pair.Split(',')[1], CultureInfo.InvariantCulture)).ToList();
        return [Mark(closes.Max(), isHighest: true), Mark(closes.Min(), isHighest: false)];

        StageGraphMark Mark(decimal price, bool isHighest)
        {
            var index = closes.ToList().LastIndexOf(price);
            var share = (decimal)index / (closes.Count - 1);
            var side = share < MarkEdgeShare ? "start" : share > 1 - MarkEdgeShare ? "end" : "middle";
            return new StageGraphMark(extremeText(price), Percent(share), Percent(tops[index] / LineHeight), side, isHighest);
        }
    }

    private static string Text(FormattableString value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Percent(decimal share) => (share * 100m).ToString("0.##", CultureInfo.InvariantCulture) + "%";
}
