using Microsoft.AspNetCore.Mvc;

namespace VirtualEconomyIndex.Web.Components.RouteMap;

/// <summary>
/// The markets of a game as stars at their true places, with the price in each and the best trip between two of them lit. The
/// script lets the visitor choose two markets. The page prints the same prices in a table.
/// </summary>
public sealed class RouteMapViewComponent : ViewComponent
{
    /// <param name="content">The markets and the trip.</param>
    /// <param name="identifier">The id of the section, for its heading.</param>
    public IViewComponentResult Invoke(RouteMapContent content, string identifier = "route-map")
    {
        ArgumentNullException.ThrowIfNull(content);
        ViewData["Identifier"] = identifier;

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/RouteMap/Default.cshtml", content);
    }
}
