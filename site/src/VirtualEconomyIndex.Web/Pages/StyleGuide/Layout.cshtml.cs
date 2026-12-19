using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VirtualEconomyIndex.Web.Components.AdvertisingSlot;
using VirtualEconomyIndex.Web.Components.StyleGuide;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide;

/// <summary>
/// The foundation page <c>/style-guide/layout/</c>: the standard page skeleton with every advertising slot. The query
/// parameter <c>advertising</c> (<c>none</c>, <c>house</c>, <c>network</c>) sets the mode of the whole page by storing an
/// <see cref="AdvertisingSlotOverride"/> in <c>HttpContext.Items</c>; without it the mode is <c>none</c>.
/// </summary>
[StyleGuidePage]
public sealed class LayoutModel : PageModel
{
    public AdvertisingPreviewMode Mode { get; private set; } = AdvertisingPreviewMode.None;

    public IActionResult OnGet([FromQuery(Name = AdvertisingPreviewMode.QueryParameterName)] string? advertising)
    {
        var mode = AdvertisingPreviewMode.Find(advertising);
        if (mode is null)
        {
            return NotFound();
        }

        Mode = mode;
        HttpContext.Items[AdvertisingSlotOverride.ItemKey] = mode.SlotOverride;
        return Page();
    }
}
