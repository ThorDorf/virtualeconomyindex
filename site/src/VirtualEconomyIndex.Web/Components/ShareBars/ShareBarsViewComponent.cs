using Microsoft.AspNetCore.Mvc;
using VirtualEconomyIndex.Web.Components.ItemTint;

namespace VirtualEconomyIndex.Web.Components.ShareBars;

/// <summary>
/// Shares of one whole as bars from the left edge of the window, on the same ground as the stage right above. Each bar is one
/// large link. For the comparison of a handful of names; longer lists belong in the quiet table.
/// </summary>
public sealed class ShareBarsViewComponent : ViewComponent
{
    /// <param name="label">What the bars compare, for screen readers.</param>
    /// <param name="tint">The colour step of the stage above, 0 to 11, or null.</param>
    /// <param name="bars">The bars in the order they are shown. None renders nothing.</param>
    public IViewComponentResult Invoke(string label, int? tint, IReadOnlyList<ShareBar> bars)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentNullException.ThrowIfNull(bars);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return bars.Count == 0
            ? Content(string.Empty)
            : View("/Components/ShareBars/Default.cshtml", new ShareBarsViewModel(label, ItemTintColour.AttributeValue(tint), bars));
    }
}
