using Microsoft.AspNetCore.Mvc;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.SparklineRendering;

namespace VirtualEconomyIndex.Web.Components.Sparkline;

/// <summary>
/// The inline SVG sparkline of tables and cards (design document section 4.2 and 6.2). It is hidden from assistive
/// technology: the percentage printed beside it carries the information, so a caller must never show it without one.
/// </summary>
public sealed class SparklineViewComponent : ViewComponent
{
    private const int EmptyDashLength = 16;

    /// <summary>Builds the sparkline.</summary>
    /// <param name="points">The daily closes, 7 or 30 of them. Required. Fewer than two points draw the empty dash.</param>
    /// <param name="width">The width in units. Defaults to 120.</param>
    /// <param name="height">The height in units. Defaults to 32.</param>
    public IViewComponentResult Invoke(IReadOnlyList<decimal> points, int width = 120, int height = 32)
    {
        ArgumentNullException.ThrowIfNull(points);

        var rendering = SparklineRenderer.Render(points, width, height);
        var dashStart = Math.Max(0, (rendering.Width - EmptyDashLength) / 2);
        var dashEnd = dashStart + Math.Min(EmptyDashLength, rendering.Width);

        var model = new SparklineViewModel(
            rendering.IsEmpty ? "empty" : ModifierOf(rendering.Direction),
            rendering.IsEmpty,
            rendering.PolylinePoints,
            rendering.Width,
            rendering.Height,
            dashStart,
            dashEnd,
            rendering.Height / 2);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/Sparkline/Default.cshtml", model);
    }

    private static string ModifierOf(ChangeDirection direction) => direction switch
    {
        ChangeDirection.Gain => "gain",
        ChangeDirection.Loss => "loss",
        _ => "neutral",
    };
}
