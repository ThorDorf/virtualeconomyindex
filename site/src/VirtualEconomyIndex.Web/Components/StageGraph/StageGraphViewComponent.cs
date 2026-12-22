using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.SparklineRendering;

namespace VirtualEconomyIndex.Web.Components.StageGraph;

/// <summary>
/// The price line an item stands on, from edge to edge of its stage. It is decoration for assistive technology: the price, its
/// change and the data table say the same in words. The script <c>stage-graph</c> shows the price of the day under the pointer.
/// </summary>
public sealed class StageGraphViewComponent : ViewComponent
{
    private const int LineWidth = 1000;
    private const int LineHeight = 100;

    /// <summary>The ground below the lowest point of the line, where the price is printed.</summary>
    private const int GroundHeight = 130;

    /// <summary>The room right of the last point, so that its dot is whole.</summary>
    private const int EndGap = 16;

    /// <summary>The empty edge the renderer leaves around the line.</summary>
    private const int RendererPadding = 2;

    /// <param name="points">The daily closes, oldest first; a missing day keeps the close before it. Fewer than two draw nothing.</param>
    public IViewComponentResult Invoke(IReadOnlyList<ChartPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);

        // One close per day, so that the script finds the day of a point by counting from the first day.
        var closes = GapFiller.Fill(points).Select(point => point.Value).ToList();
        var line = SparklineRenderer.Render(closes, LineWidth, LineHeight);
        if (line.IsEmpty)
        {
            return Content(string.Empty);
        }

        var viewWidth = LineWidth - RendererPadding + EndGap;
        var viewHeight = LineHeight + GroundHeight;
        var lastTop = decimal.Parse(line.PolylinePoints[(line.PolylinePoints.LastIndexOf(',') + 1)..], CultureInfo.InvariantCulture);
        var right = RendererPadding + viewWidth;

        var model = new StageGraphViewModel(
            line.PolylinePoints,
            Text($"{line.PolylinePoints} {right},{lastTop} {right},{viewHeight} {RendererPadding},{viewHeight}"),
            Text($"{RendererPadding} 0 {viewWidth} {viewHeight}"),
            Percent((LineWidth - 2m * RendererPadding) / viewWidth),
            Percent(lastTop / viewHeight),
            points[0].Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            string.Join(' ', closes.Select(close => close.ToString("0.####", CultureInfo.InvariantCulture))));

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/StageGraph/Default.cshtml", model);
    }

    private static string Text(FormattableString value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Percent(decimal share) => (share * 100m).ToString("0.##", CultureInfo.InvariantCulture) + "%";
}
