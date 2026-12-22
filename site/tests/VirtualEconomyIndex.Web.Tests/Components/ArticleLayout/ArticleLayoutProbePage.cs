using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.Hosting;
using VirtualEconomyIndex.Web.Components.ArticleLayout;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;
using VirtualEconomyIndex.Web.Tests.Components.ArticleLayout;

// Test-only compiled Razor page for the article layout (convention C11). The test project is not a Razor project, so the
// page is written by hand in the shape the Razor compiler produces (see Layout/LayoutProbeViews.cs).
[assembly: RazorCompiledItem(typeof(ArticleLayoutProbePage), "mvc.1.0.razor-page", ArticleLayoutProbePage.ViewPath)]

namespace VirtualEconomyIndex.Web.Tests.Components.ArticleLayout;

/// <summary>
/// A page at <see cref="RoutePath"/> that uses <c>_ArticleLayout</c> with the fixture content of the full example. With
/// <c>details=1</c> it also defines the optional sections; with <c>headings=0</c> its article has no headings.
/// </summary>
[RazorCompiledItemMetadata("RouteTemplate", RoutePath)]
[RazorCompiledItemMetadata("Identifier", ViewPath)]
public sealed class ArticleLayoutProbePage : Page
{
    public const string RoutePath = "/testing/article-layout/";
    public const string ViewPath = "/Pages/Testing/ArticleLayoutProbe.cshtml";

    public ViewDataDictionary<ArticleLayoutProbePage> ViewData => (ViewDataDictionary<ArticleLayoutProbePage>)PageContext.ViewData;

    public ArticleLayoutProbePage Model => ViewData.Model;

    public override Task ExecuteAsync()
    {
        Layout = "_ArticleLayout";
        ViewData[LayoutViewDataKeys.Title] = "Article layout probe";
        ViewData[ArticleLayoutModel.ViewDataKey] = HttpContext.Request.Query["headings"] == "0"
            ? ArticleLayoutFixtures.Full with { Headings = [] }
            : ArticleLayoutFixtures.Full;
        Write(ArticleLayoutFixtures.Body);

        if (HttpContext.Request.Query["details"] == "1")
        {
            DefineSection("BylineDetails", () =>
            {
                WriteLiteral("<span id=\"probe-byline\">4 minutes</span>");
                return Task.CompletedTask;
            });
            DefineSection("AfterContent", () =>
            {
                WriteLiteral("<div id=\"probe-after\"></div>");
                return Task.CompletedTask;
            });
        }

        return Task.CompletedTask;
    }
}
