using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Components.AdvertisingSlot;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Tests.Components.AdvertisingSlot;

// A test-only compiled Razor page, written by hand in the shape the Razor compiler produces (as LayoutProbeViews.cs does).
// It is found only when AdvertisingSlotWebApplicationFactory adds this assembly as an application part.
[assembly: RazorCompiledItem(typeof(AdvertisingSlotProbePage), "mvc.1.0.razor-page", AdvertisingSlotProbePage.ViewPath)]

namespace VirtualEconomyIndex.Web.Tests.Components.AdvertisingSlot;

/// <summary>
/// A page at <see cref="RoutePath"/> that renders the partial <c>_AdvertisingSlot</c> once per slot named in the query
/// parameter <c>slots</c> (comma-separated), inside <c>&lt;div data-test="slots"&gt;</c>. Other query parameters:
/// <c>mode=none|house|network</c> stores an <see cref="AdvertisingSlotOverride"/> (not rendered; network <c>None</c>;
/// network <see cref="ExampleNetwork"/>), <c>hide=1</c> sets <c>ViewData["HideAdvertising"]</c>, <c>layout=0</c> renders
/// the page without the shared layout.
/// </summary>
[RazorCompiledItemMetadata("RouteTemplate", RoutePath)]
[RazorCompiledItemMetadata("Identifier", ViewPath)]
public sealed class AdvertisingSlotProbePage : Page
{
    public const string RoutePath = "/testing/advertising-slot-probe/";
    public const string ViewPath = "/Pages/Testing/AdvertisingSlotProbe.cshtml";
    public const string ExampleNetwork = "Example";

    /// <summary>The page type the tests give every slot.</summary>
    public const string PageType = "Probe";

    public ViewDataDictionary<AdvertisingSlotProbePage> ViewData => (ViewDataDictionary<AdvertisingSlotProbePage>)PageContext.ViewData;

    public AdvertisingSlotProbePage Model => ViewData.Model;

    public override async Task ExecuteAsync()
    {
        ViewData[LayoutViewDataKeys.Title] = "Advertising slot probe";
        ViewData[LayoutViewDataKeys.PageType] = PageType;
        ViewData[LayoutViewDataKeys.RobotsDirective] = "noindex, nofollow";

        var query = HttpContext.Request.Query;
        if (query["layout"] == "0")
        {
            Layout = null;
        }

        if (query["hide"] == "1")
        {
            ViewData[LayoutViewDataKeys.HideAdvertising] = true;
        }

        var slotOverride = query["mode"].ToString() switch
        {
            "none" => new AdvertisingSlotOverride(false, AdvertisingSlotOptions.NoNetwork),
            "house" => new AdvertisingSlotOverride(true, AdvertisingSlotOptions.NoNetwork),
            "network" => new AdvertisingSlotOverride(true, ExampleNetwork),
            _ => null,
        };
        if (slotOverride is not null)
        {
            HttpContext.Items[AdvertisingSlotOverride.ItemKey] = slotOverride;
        }

        var htmlHelper = HttpContext.RequestServices.GetRequiredService<IHtmlHelper>();
        ((IViewContextAware)htmlHelper).Contextualize(ViewContext);

        WriteLiteral("<h1>Advertising slot probe</h1><div data-test=\"slots\">");
        foreach (var slotName in query["slots"].ToString().Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var slot = Enum.Parse<AdvertisingSlotName>(slotName);
            Write(await htmlHelper.PartialAsync("_AdvertisingSlot", slot));
        }

        WriteLiteral("</div>");
    }
}
