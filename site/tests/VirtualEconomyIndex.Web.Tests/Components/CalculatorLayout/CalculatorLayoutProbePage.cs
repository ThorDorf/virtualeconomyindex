using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.Hosting;
using VirtualEconomyIndex.Web.Components.CalculatorLayout;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;
using VirtualEconomyIndex.Web.Tests.Components.CalculatorLayout;

// Test-only compiled Razor page for the calculator layout (convention C11), written by hand in the shape the Razor
// compiler produces (see Layout/LayoutProbeViews.cs).
[assembly: RazorCompiledItem(typeof(CalculatorLayoutProbePage), "mvc.1.0.razor-page", CalculatorLayoutProbePage.ViewPath)]

namespace VirtualEconomyIndex.Web.Tests.Components.CalculatorLayout;

/// <summary>
/// A page at <see cref="RoutePath"/> that uses <c>_CalculatorLayout</c>. Query parameters: <c>model=0</c> leaves the
/// model out, <c>rail=1</c> defines the rail section.
/// </summary>
[RazorCompiledItemMetadata("RouteTemplate", RoutePath)]
[RazorCompiledItemMetadata("Identifier", ViewPath)]
public sealed class CalculatorLayoutProbePage : Page
{
    public const string RoutePath = "/testing/calculator-layout/";
    public const string ViewPath = "/Pages/Testing/CalculatorLayoutProbe.cshtml";

    public ViewDataDictionary<CalculatorLayoutProbePage> ViewData => (ViewDataDictionary<CalculatorLayoutProbePage>)PageContext.ViewData;

    public CalculatorLayoutProbePage Model => ViewData.Model;

    public override Task ExecuteAsync()
    {
        var query = HttpContext.Request.Query;
        Layout = "_CalculatorLayout";
        ViewData[LayoutViewDataKeys.Title] = "Calculator layout probe";
        if (query["model"] != "0")
        {
            ViewData[CalculatorLayoutModel.ViewDataKey] = CalculatorLayoutFixtures.Model;
        }

        Section("Inputs", "<input name=\"amount\">");
        Section("Results", "<p>Result content</p>");
        Section("Formula", "<p>Formula content</p>");
        Section("Head", "<meta name=\"probe\" content=\"head\">");
        if (query["rail"] == "1")
        {
            Section("Rail", "<p>Rail content</p>");
        }

        WriteLiteral("<p id=\"after\">Rest of the page</p>");
        return Task.CompletedTask;
    }

    private void Section(string name, string html) => DefineSection(name, () =>
    {
        WriteLiteral(html);
        return Task.CompletedTask;
    });
}
