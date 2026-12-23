using Microsoft.AspNetCore.Mvc;

namespace VirtualEconomyIndex.Web.Components.WatchButton;

/// <summary>
/// The star with a word on the stage of an item, a version or a case (design document section 4.9). The page is the same for every
/// visitor (decision HOST-2): <c>watch-button.js</c> marks what this browser watches, and shows the button in the first place.
/// </summary>
public sealed class WatchButtonViewComponent : ViewComponent
{
    /// <param name="path">The address the watchlist keeps: an item page, the page of one version or a case page.</param>
    /// <param name="alias">The other address of the same thing, or null: the default version of an item has its own address and that of the item.</param>
    public IViewComponentResult Invoke(string path, string? alias = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/WatchButton/Default.cshtml", (path, alias));
    }
}
