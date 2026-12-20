using System.Globalization;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Components.AdvertisingSlot;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.EditorialSupport;
using VirtualEconomyIndex.Web.Tests.Features.Content.Documents;

// A test-only compiled Razor page, written by hand in the shape the Razor compiler produces (as AdvertisingSlotProbeViews.cs does).
// It is found only when a factory adds this assembly as an application part (AdvertisingSlotWebApplicationFactory does).
[assembly: RazorCompiledItem(typeof(ContentBodyProbePage), "mvc.1.0.razor-page", ContentBodyProbePage.ViewPath)]

namespace VirtualEconomyIndex.Web.Tests.Features.Content.Documents;

/// <summary>
/// A page at <see cref="RoutePath"/> that renders <c>_ContentBody</c> with <c>paragraphs</c> numbered paragraph segments
/// (<c>&lt;p data-paragraph="n"&gt;</c>, from 1), one heading segment first, and <c>slots</c> as the slot count, with the
/// house promotion forced on so that every placed slot writes markup. With <c>partial=1</c> a last partial segment renders
/// the <c>Rail</c> slot partial.
/// </summary>
[RazorCompiledItemMetadata("RouteTemplate", RoutePath)]
[RazorCompiledItemMetadata("Identifier", ViewPath)]
public sealed class ContentBodyProbePage : Page
{
    public const string RoutePath = "/testing/content-body-probe/";
    public const string ViewPath = "/Pages/Testing/ContentBodyProbe.cshtml";

    public ViewDataDictionary<ContentBodyProbePage> ViewData => (ViewDataDictionary<ContentBodyProbePage>)PageContext.ViewData;

    public ContentBodyProbePage Model => ViewData.Model;

    public override async Task ExecuteAsync()
    {
        ViewData[LayoutViewDataKeys.Title] = "Content body probe";
        ViewData[LayoutViewDataKeys.RobotsDirective] = "noindex, nofollow";
        Layout = null;
        HttpContext.Items[AdvertisingSlotOverride.ItemKey] = new AdvertisingSlotOverride(true, AdvertisingSlotOptions.NoNetwork);

        var query = HttpContext.Request.Query;
        var paragraphCount = int.Parse(query["paragraphs"].ToString(), CultureInfo.InvariantCulture);
        var slotCount = int.Parse(query["slots"].ToString(), CultureInfo.InvariantCulture);

        var segments = new List<ContentSegment> { new HtmlContentSegment(new HtmlString("<h2 id=\"start\">Start</h2>"), IsParagraph: false) };
        for (var number = 1; number <= paragraphCount; number++)
        {
            segments.Add(new HtmlContentSegment(new HtmlString($"<p data-paragraph=\"{number}\">Text &lt;b&gt;.</p>"), IsParagraph: true));
        }

        if (query["partial"] == "1")
        {
            // Any partial proves the segment is rendered with <partial>; the slot partial is one that exists in the host.
            segments.Add(new PartialContentSegment("~/Pages/Shared/_AdvertisingSlot.cshtml", AdvertisingSlotName.Rail));
        }

        var model = new ContentBodyViewModel(new ContentBody(segments, [], 0, []), slotCount);

        var htmlHelper = HttpContext.RequestServices.GetRequiredService<IHtmlHelper>();
        ((IViewContextAware)htmlHelper).Contextualize(ViewContext);

        WriteLiteral("<div data-test=\"body\">");
        Write(await htmlHelper.PartialAsync("~/Pages/EditorialSupport/_ContentBody.cshtml", model));
        WriteLiteral("</div>");
    }
}
