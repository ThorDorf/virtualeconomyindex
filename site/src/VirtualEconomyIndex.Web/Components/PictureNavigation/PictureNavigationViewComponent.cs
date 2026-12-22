using Microsoft.AspNetCore.Mvc;

namespace VirtualEconomyIndex.Web.Components.PictureNavigation;

/// <summary>A row of categories chosen by picture; it swipes sideways where it does not fit.</summary>
public sealed class PictureNavigationViewComponent : ViewComponent
{
    /// <param name="label">What the row chooses, for screen readers, such as "Categories".</param>
    /// <param name="items">The categories, in the order they are shown.</param>
    public IViewComponentResult Invoke(string label, IReadOnlyList<PictureNavigationItem> items)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentNullException.ThrowIfNull(items);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/PictureNavigation/Default.cshtml", new PictureNavigationViewModel(label, items));
    }
}
