using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.Hosting;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Tests.Layout;

// Test-only compiled Razor items. The test project is not a Razor project, so these classes are written by hand in the
// shape the Razor compiler produces (a class per view plus one RazorCompiledItem attribute per class). They are found
// only when LayoutWebApplicationFactory adds this assembly as an application part, never in production.
[assembly: RazorCompiledItem(typeof(LayoutProbePage), "mvc.1.0.razor-page", LayoutProbePage.ViewPath)]
[assembly: RazorCompiledItem(typeof(PublicLayoutProbePage), "mvc.1.0.razor-page", PublicLayoutProbePage.ViewPath)]
[assembly: RazorCompiledItem(typeof(BodyEndProbeFirstView), "mvc.1.0.view", BodyEndProbeFirstView.ViewPath)]
[assembly: RazorCompiledItem(typeof(BodyEndProbeSecondView), "mvc.1.0.view", BodyEndProbeSecondView.ViewPath)]

namespace VirtualEconomyIndex.Web.Tests.Layout;

/// <summary>
/// A page at <see cref="RoutePath"/> that uses the shared layout through <c>Pages/_ViewStart.cshtml</c>. Query parameters:
/// <c>rail=1</c> defines the <c>Rail</c> section, <c>head=1</c> defines the <c>Head</c> section, <c>scripts=a,b</c>
/// requires those scripts in order, <c>game=cs2</c> makes it a page of that game.
/// </summary>
[RazorCompiledItemMetadata("RouteTemplate", RoutePath)]
[RazorCompiledItemMetadata("Identifier", ViewPath)]
public sealed class LayoutProbePage : Page
{
    public const string RoutePath = "/testing/layout-probe/";
    public const string ViewPath = "/Pages/Testing/LayoutProbe.cshtml";
    public const string Title = "Layout probe";
    public const string RobotsDirective = "noindex, nofollow";

    public ViewDataDictionary<LayoutProbePage> ViewData => (ViewDataDictionary<LayoutProbePage>)PageContext.ViewData;

    public LayoutProbePage Model => ViewData.Model;

    public override Task ExecuteAsync()
    {
        ViewData[LayoutViewDataKeys.PageType] = VirtualEconomyIndex.Web.Tests.Components.AdvertisingSlot.AdvertisingSlotProbePage.PageType;
        ViewData[LayoutViewDataKeys.Title] = Title;
        ViewData[LayoutViewDataKeys.RobotsDirective] = RobotsDirective;

        var query = HttpContext.Request.Query;
        ViewData[LayoutViewDataKeys.CurrentGameSlug] = (string?)query["game"];
        var registry = HttpContext.RequestServices.GetRequiredService<IPageScriptRegistry>();
        foreach (var scriptName in query["scripts"].ToString().Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            registry.Require(scriptName);
        }

        if (query["rail"] == "1")
        {
            DefineSection("Rail", () =>
            {
                WriteLiteral("<p data-test=\"rail-content\">Rail</p>");
                return Task.CompletedTask;
            });
        }

        if (query["head"] == "1")
        {
            DefineSection("Head", () =>
            {
                WriteLiteral("<meta name=\"probe\" content=\"head-section\">");
                return Task.CompletedTask;
            });
        }

        WriteLiteral("<h1>Layout probe</h1>");
        return Task.CompletedTask;
    }
}

/// <summary>The page model of <see cref="PublicLayoutProbePage"/>: a <see cref="PublicPageModel"/> that fills its metadata.</summary>
public sealed class PublicLayoutProbeModel : PublicPageModel
{
    public void OnGet()
    {
        Metadata.Title = PublicLayoutProbePage.Title;
        Metadata.Description = "Probe description";
        Metadata.CanonicalPath = "/testing/public-layout-probe/";
        Metadata.IndexState = IndexState.Indexable;
    }
}

/// <summary>A page at <see cref="RoutePath"/> whose model is a <see cref="PublicPageModel"/>; it sets no view data for the head.</summary>
[RazorCompiledItemMetadata("RouteTemplate", RoutePath)]
[RazorCompiledItemMetadata("Identifier", ViewPath)]
public sealed class PublicLayoutProbePage : Page
{
    public const string RoutePath = "/testing/public-layout-probe/";
    public const string ViewPath = "/Pages/Testing/PublicLayoutProbe.cshtml";
    public const string Title = "Public layout probe";

    public ViewDataDictionary<PublicLayoutProbeModel> ViewData => (ViewDataDictionary<PublicLayoutProbeModel>)PageContext.ViewData;

    public PublicLayoutProbeModel Model => ViewData.Model;

    public override Task ExecuteAsync()
    {
        WriteLiteral("<h1>Public layout probe</h1>");
        return Task.CompletedTask;
    }
}

/// <summary>A partial at <c>Pages/Shared/BodyEnd/_ProbeFirst.cshtml</c>.</summary>
public sealed class BodyEndProbeFirstView : RazorPage<object>
{
    public const string ViewPath = "/Pages/Shared/BodyEnd/_ProbeFirst.cshtml";

    public override Task ExecuteAsync()
    {
        WriteLiteral("<div data-test=\"body-end-probe-first\"></div>");
        return Task.CompletedTask;
    }
}

/// <summary>A partial at <c>Pages/Shared/BodyEnd/_ProbeSecond.cshtml</c>.</summary>
public sealed class BodyEndProbeSecondView : RazorPage<object>
{
    public const string ViewPath = "/Pages/Shared/BodyEnd/_ProbeSecond.cshtml";

    public override Task ExecuteAsync()
    {
        WriteLiteral("<div data-test=\"body-end-probe-second\"></div>");
        return Task.CompletedTask;
    }
}
