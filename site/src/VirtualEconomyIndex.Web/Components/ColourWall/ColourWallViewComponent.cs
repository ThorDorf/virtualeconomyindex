using Microsoft.AspNetCore.Mvc;

namespace VirtualEconomyIndex.Web.Components.ColourWall;

/// <summary>
/// Items that are a colour, such as dyes: every item is a large swatch in its exact colour with its name and price on it, from
/// edge to edge of the window. Ordered by colour; the script adds the choice to order it by price.
/// </summary>
public sealed class ColourWallViewComponent : ViewComponent
{
    /// <param name="content">The heading and the swatches. No swatches render nothing.</param>
    public IViewComponentResult Invoke(ColourWallContent content)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (content.Tiles.Count == 0)
        {
            return Content(string.Empty);
        }

        var ordered = content with { Tiles = [.. content.Tiles.OrderBy(tile => tile.Colour.Order).ThenBy(tile => tile.Name, StringComparer.Ordinal)] };

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/ColourWall/Default.cshtml", ordered);
    }
}
