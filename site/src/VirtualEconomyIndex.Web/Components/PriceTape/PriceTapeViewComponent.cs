using Microsoft.AspNetCore.Mvc;

namespace VirtualEconomyIndex.Web.Components.PriceTape;

/// <summary>
/// Real prices that move through a bar at the top of the page, like those of a stock exchange. A checkbox stops them, without a
/// script; for visitors who want less motion they stand still and can be moved by hand.
/// </summary>
public sealed class PriceTapeViewComponent : ViewComponent
{
    /// <summary>Fewer entries do not fill a wide window, and move at another speed.</summary>
    private const int MinimumEntryCount = 28;

    public IViewComponentResult Invoke(IReadOnlyList<PriceTapeEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        if (entries.Count == 0)
        {
            return Content(string.Empty);
        }

        var repeats = (MinimumEntryCount + entries.Count - 1) / entries.Count;
        return View("/Components/PriceTape/Default.cshtml", (entries, repeats));
    }
}
