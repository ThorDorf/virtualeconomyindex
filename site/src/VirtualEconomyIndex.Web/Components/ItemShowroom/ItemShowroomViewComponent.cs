using Microsoft.AspNetCore.Mvc;

namespace VirtualEconomyIndex.Web.Components.ItemShowroom;

/// <summary>
/// A stage and, below it, the row of all its items. Without a script the row leads to the pages of the items. The script
/// <c>item-showroom</c> brings the chosen one onto the stage instead: the colour changes, the line redraws and the number counts.
/// </summary>
public sealed class ItemShowroomViewComponent : ViewComponent
{
    public IViewComponentResult Invoke(ItemShowroomContent content)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentOutOfRangeException.ThrowIfZero(content.Stages.Count);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/ItemShowroom/Default.cshtml", content);
    }
}
