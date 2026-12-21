using Microsoft.AspNetCore.Mvc;

namespace VirtualEconomyIndex.Web.Components.Tabs;

/// <summary>
/// A row of links that switch between URLs of one page family (design document section 4.5). Tabs are links, not
/// client-side panels, so the component works without JavaScript and does not use the tablist role.
/// </summary>
public sealed class TabsViewComponent : ViewComponent
{
    /// <summary>Renders the row; an empty list renders nothing.</summary>
    /// <param name="items">The tabs in display order. Required.</param>
    /// <param name="label">The accessible name of the navigation. Required.</param>
    public IViewComponentResult Invoke(IReadOnlyList<TabItem> items, string label)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(label);

        if (items.Count == 0)
        {
            return Content(string.Empty);
        }

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/Tabs/Default.cshtml", new TabsViewModel(label, items));
    }
}
