using VirtualEconomyIndex.Web.Tests.Components.GlossaryTermLayout;
using Microsoft.AspNetCore.Razor.Hosting;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using VirtualEconomyIndex.Web.Components.GlossaryTermLayout;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

// Test-only compiled Razor page for the glossary term layout (convention C11). The test project is not a Razor project,
// so the page is written by hand in the shape the Razor compiler produces (see Layout/LayoutProbeViews.cs).
[assembly: RazorCompiledItem(typeof(GlossaryTermLayoutProbePage), "mvc.1.0.razor-page", GlossaryTermLayoutProbePage.ViewPath)]

namespace VirtualEconomyIndex.Web.Tests.Components.GlossaryTermLayout;

/// <summary>
/// A page at <see cref="RoutePath"/> that uses <c>_GlossaryTermLayout</c> with the fixture content of the full example.
/// Query parameters: <c>live=0</c> omits the live example section, <c>links=0</c> uses the model without link lists.
/// </summary>
[RazorCompiledItemMetadata("RouteTemplate", RoutePath)]
[RazorCompiledItemMetadata("Identifier", ViewPath)]
public sealed class GlossaryTermLayoutProbePage : Page
{
    public const string RoutePath = "/testing/glossary-term-layout/";
    public const string ViewPath = "/Pages/Testing/GlossaryTermLayoutProbe.cshtml";
    public const string Title = "Glossary term layout probe";

    public ViewDataDictionary<GlossaryTermLayoutProbePage> ViewData => (ViewDataDictionary<GlossaryTermLayoutProbePage>)PageContext.ViewData;

    public GlossaryTermLayoutProbePage Model => ViewData.Model;

    public override Task ExecuteAsync()
    {
        var query = HttpContext.Request.Query;
        Layout = "_GlossaryTermLayout";
        ViewData[LayoutViewDataKeys.Title] = Title;
        ViewData[GlossaryTermLayoutModel.ViewDataKey] = query["links"] == "0"
            ? GlossaryTermLayoutFixtures.WithoutLinks
            : GlossaryTermLayoutFixtures.Full;

        DefineSection("Example", () =>
        {
            Write(GlossaryTermLayoutFixtures.ExampleBody);
            return Task.CompletedTask;
        });

        if (query["live"] != "0")
        {
            DefineSection("LiveExample", () =>
            {
                Write(GlossaryTermLayoutFixtures.LiveExampleBody);
                return Task.CompletedTask;
            });
        }

        return Task.CompletedTask;
    }
}
