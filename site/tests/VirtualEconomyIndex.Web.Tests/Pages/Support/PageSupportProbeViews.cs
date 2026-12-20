using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.Hosting;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

// Test-only compiled Razor items, written by hand in the shape the Razor compiler produces (as Layout/LayoutProbeViews.cs
// does). They are found only when PageSupportWebApplicationFactory adds this assembly as an application part.
[assembly: RazorCompiledItem(typeof(PageSectionsProbePage), "mvc.1.0.razor-page", PageSectionsProbePage.ViewPath)]
[assembly: RazorCompiledItem(typeof(ProbeSectionView), "mvc.1.0.view", ProbeSectionView.ViewPath)]
[assembly: RazorCompiledItem(typeof(OtherProbeSectionView), "mvc.1.0.view", OtherProbeSectionView.ViewPath)]

namespace VirtualEconomyIndex.Web.Tests.Pages.Support;

/// <summary>
/// A test page at <see cref="RoutePath"/>, without the shared layout. It asks the section host for the sections of
/// <see cref="ProbePageContext"/> without naming any section class and renders them with <c>_PageSections</c>, inside
/// <c>&lt;div data-test="sections"&gt;</c>. Query parameters: <c>from</c> and <c>to</c> limit the range (default: all);
/// <c>updated</c> (ISO 8601) also renders <c>_DataUpdatedLine</c> with that instant inside <c>&lt;div data-test="updated"&gt;</c>.
/// </summary>
[RazorCompiledItemMetadata("RouteTemplate", RoutePath)]
[RazorCompiledItemMetadata("Identifier", ViewPath)]
public sealed class PageSectionsProbePage : Page
{
    public const string RoutePath = "/testing/page-sections-probe/";
    public const string ViewPath = "/Pages/Testing/PageSectionsProbe.cshtml";

    public ViewDataDictionary<PageSectionsProbePage> ViewData => (ViewDataDictionary<PageSectionsProbePage>)PageContext.ViewData;

    public PageSectionsProbePage Model => ViewData.Model;

    public override async Task ExecuteAsync()
    {
        Layout = null;
        var query = HttpContext.Request.Query;
        var from = int.TryParse(query["from"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var fromValue) ? fromValue : int.MinValue;
        var to = int.TryParse(query["to"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var toValue) ? toValue : int.MaxValue;

        var loader = HttpContext.RequestServices.GetRequiredService<IPageSectionLoader<ProbePageContext>>();
        var sections = await loader.LoadAsync(new ProbePageContext("probe"), HttpContext.RequestAborted);

        var htmlHelper = HttpContext.RequestServices.GetRequiredService<IHtmlHelper>();
        ((IViewContextAware)htmlHelper).Contextualize(ViewContext);

        WriteLiteral("<h1>Page sections probe</h1><div data-test=\"sections\">");
        Write(await htmlHelper.PartialAsync("~/Pages/Support/_PageSections.cshtml", new PageSectionRange(sections, from, to)));
        WriteLiteral("</div>");

        var updated = query["updated"].ToString();
        if (updated.Length > 0)
        {
            var instant = DateTime.Parse(updated, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);
            WriteLiteral("<div data-test=\"updated\">");
            Write(await htmlHelper.PartialAsync("~/Pages/Support/_DataUpdatedLine.cshtml", instant));
            WriteLiteral("</div>");
        }
    }
}

/// <summary>The context record of the probe page.</summary>
public sealed record ProbePageContext(string Name);

/// <summary>A section partial at <see cref="ViewPath"/> that writes its string model.</summary>
public sealed class ProbeSectionView : RazorPage<object>
{
    public const string ViewPath = "/Pages/Testing/_ProbeSection.cshtml";

    public override Task ExecuteAsync()
    {
        WriteLiteral("<section data-test=\"section\" data-partial=\"probe\">");
        Write(Model);
        WriteLiteral("</section>");
        return Task.CompletedTask;
    }
}

/// <summary>A second section partial at <see cref="ViewPath"/>, so the test sees each section use its own partial.</summary>
public sealed class OtherProbeSectionView : RazorPage<object>
{
    public const string ViewPath = "/Pages/Testing/_OtherProbeSection.cshtml";

    public override Task ExecuteAsync()
    {
        WriteLiteral("<section data-test=\"section\" data-partial=\"other\">");
        Write(Model);
        WriteLiteral("</section>");
        return Task.CompletedTask;
    }
}

/// <summary>A fake section with order 300 that uses <see cref="ProbeSectionView"/>.</summary>
public sealed class LateProbeSection : IPageSection<ProbePageContext>
{
    public int Order => 300;

    public string PartialPath => "~" + ProbeSectionView.ViewPath;

    public ValueTask<object?> BuildModelAsync(ProbePageContext context, CancellationToken cancellationToken) =>
        ValueTask.FromResult<object?>("late section of " + context.Name);
}

/// <summary>A fake section with order 200 that uses <see cref="OtherProbeSectionView"/>.</summary>
public sealed class EarlyProbeSection : IPageSection<ProbePageContext>
{
    public int Order => 200;

    public string PartialPath => "~" + OtherProbeSectionView.ViewPath;

    public ValueTask<object?> BuildModelAsync(ProbePageContext context, CancellationToken cancellationToken) =>
        ValueTask.FromResult<object?>("early section of " + context.Name);
}

/// <summary>A fake section with order 250 whose builder throws; the page must still answer.</summary>
public sealed class BrokenProbeSection : IPageSection<ProbePageContext>
{
    public int Order => 250;

    public string PartialPath => "~" + ProbeSectionView.ViewPath;

    public ValueTask<object?> BuildModelAsync(ProbePageContext context, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("The broken probe section failed.");
}
