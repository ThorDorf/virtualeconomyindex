using System.Net;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using VirtualEconomyIndex.Web.Components.HeadScript;
using VirtualEconomyIndex.Web.Seo.Head;

namespace VirtualEconomyIndex.Web.Tests.Layout;

/// <summary>The shared layout rendered around a test page (design document section 3.4, decision HOST-2).</summary>
public sealed class LayoutRenderingTests : IClassFixture<LayoutRenderingTests.Host>
{
    private readonly Host host;

    public LayoutRenderingTests(Host host)
    {
        this.host = host;
    }

    [Fact]
    public async Task The_skip_link_is_the_first_element_of_the_body()
    {
        var (_, document) = await LoadAsync(LayoutProbePage.RoutePath);

        var first = document.Body!.FirstElementChild!;
        Assert.Equal("A", first.TagName);
        Assert.Equal("skip-link", first.ClassName);
        Assert.Equal("#main", first.GetAttribute("href"));
        Assert.Equal("Skip to main content", first.TextContent);
    }

    [Fact]
    public async Task The_body_regions_are_in_the_order_of_the_page_skeleton()
    {
        var (_, document) = await LoadAsync(LayoutProbePage.RoutePath + "?rail=1&scripts=layout-probe");

        var regions = document.Body!.Children.Select(Describe).ToList();

        Assert.Equal(
            [
                "a.skip-link",
                "header.site-header",
                "div.page page--with-rail",
                "footer.site-footer",
                "div#consent-banner",
                "div#toast-region",
                "div[body-end-probe-first]",
                "div[body-end-probe-second]",
            ],
            regions.TakeWhile(region => region != "script").Where(IsSkeletonOrProbeRegion));

        // Components on the page (for example the header) may require scripts of their own; every element after the
        // body-end partials is a script.
        var scripts = regions.SkipWhile(region => region != "script").ToList();
        Assert.NotEmpty(scripts);
        Assert.All(scripts, region => Assert.Equal("script", region));
        var page = document.QuerySelector("body > div.page")!;
        Assert.Equal(["main#main", "aside"], page.Children.Select(child => child.Id is { Length: > 0 } id ? $"{child.LocalName}#{id}" : child.LocalName));
    }

    [Fact]
    public async Task There_is_exactly_one_main_element_with_the_main_identifier()
    {
        var (_, document) = await LoadAsync(LayoutProbePage.RoutePath);

        var main = Assert.Single(document.QuerySelectorAll("main"));
        Assert.Equal("main", main.Id);
        Assert.Equal("page__main", main.ClassName);
        Assert.Equal("Layout probe", main.QuerySelector("h1")!.TextContent);
    }

    [Fact]
    public async Task The_root_element_is_english_and_follows_the_device_theme()
    {
        var (_, document) = await LoadAsync(LayoutProbePage.RoutePath);

        Assert.Equal("en", document.DocumentElement.GetAttribute("lang"));
        Assert.Equal("system", document.DocumentElement.GetAttribute("data-theme"));
    }

    [Fact]
    public async Task The_head_starts_with_the_character_set_and_the_inline_head_script()
    {
        var (_, document) = await LoadAsync(LayoutProbePage.RoutePath);

        var nodes = document.Head!.ChildNodes.Where(node => node.NodeType != NodeType.Text).ToList();
        Assert.Equal("utf-8", ((IElement)nodes[0]).GetAttribute("charset"));
        var headScript = Assert.IsAssignableFrom<IElement>(nodes[1]);
        Assert.Equal("script", headScript.LocalName);
        Assert.False(headScript.HasAttribute("src"));
        Assert.Equal(ThemeHeadScript.Content, headScript.TextContent);
        Assert.Equal("viewport", ((IElement)nodes[2]).GetAttribute("name"));
    }

    [Fact]
    public async Task The_head_has_one_style_sheet_the_font_preload_and_the_icons()
    {
        var (_, document) = await LoadAsync(LayoutProbePage.RoutePath);

        var styleSheet = Assert.Single(document.QuerySelectorAll("link[rel=stylesheet]"));
        Assert.StartsWith("/styles/site.css", styleSheet.GetAttribute("href"), StringComparison.Ordinal);

        var preload = Assert.Single(document.QuerySelectorAll("link[rel=preload]"));
        Assert.Equal("font", preload.GetAttribute("as"));
        Assert.Equal("font/woff2", preload.GetAttribute("type"));
        Assert.Equal("/fonts/inter-latin-variable.woff2", preload.GetAttribute("href"));
        Assert.True(preload.HasAttribute("crossorigin"));

        Assert.NotNull(document.QuerySelector("link[rel=icon][href='/favicon.svg']"));
        Assert.NotNull(document.QuerySelector("link[rel=icon][href='/favicon.ico']"));
        Assert.NotNull(document.QuerySelector("link[rel=apple-touch-icon][href='/apple-touch-icon.png']"));
    }

    [Fact]
    public async Task A_page_with_a_public_page_model_renders_one_title_one_canonical_link_and_one_robots_meta_after_the_head_script()
    {
        var (_, document) = await LoadAsync(PublicLayoutProbePage.RoutePath);

        Assert.Equal(PublicLayoutProbePage.Title, Assert.Single(document.QuerySelectorAll("title")).TextContent);
        var canonical = Assert.Single(document.QuerySelectorAll("link[rel=canonical]"));
        Assert.EndsWith("/testing/public-layout-probe/", canonical.GetAttribute("href"), StringComparison.Ordinal);
        Assert.Equal(RobotsDirectiveResolver.IndexableDirective, Assert.Single(document.QuerySelectorAll("meta[name=robots]")).GetAttribute("content"));
        Assert.Single(document.QuerySelectorAll("link[rel=stylesheet]"));

        var head = document.Head!.Children.ToList();
        var headScript = head.IndexOf(Assert.Single(head, element => element.LocalName == "script" && !element.HasAttribute("src")));
        Assert.True(headScript < head.IndexOf(document.QuerySelector("title")!));
        Assert.True(headScript < head.IndexOf(canonical));
    }

    [Fact]
    public async Task A_page_without_a_public_page_model_takes_its_title_and_robots_directive_from_view_data()
    {
        var (_, document) = await LoadAsync(LayoutProbePage.RoutePath);

        Assert.Equal(LayoutProbePage.Title, Assert.Single(document.QuerySelectorAll("title")).TextContent);
        Assert.Equal(LayoutProbePage.RobotsDirective, Assert.Single(document.QuerySelectorAll("meta[name=robots]")).GetAttribute("content"));
    }

    [Fact]
    public async Task The_head_section_is_written_last_in_the_head()
    {
        var (_, document) = await LoadAsync(LayoutProbePage.RoutePath + "?head=1");

        Assert.Equal("probe", document.Head!.LastElementChild!.GetAttribute("name"));
    }

    [Fact]
    public async Task A_page_without_a_rail_has_no_aside()
    {
        var (_, document) = await LoadAsync(LayoutProbePage.RoutePath);

        var page = Assert.Single(document.QuerySelectorAll("body > div.page"));
        Assert.Equal("page", page.ClassName);
        Assert.Empty(document.QuerySelectorAll("aside"));
    }

    [Fact]
    public async Task A_page_with_a_rail_renders_the_rail_hidden_below_the_wide_breakpoint()
    {
        var (_, document) = await LoadAsync(LayoutProbePage.RoutePath + "?rail=1");

        var page = Assert.Single(document.QuerySelectorAll("body > div.page"));
        Assert.Equal("page page--with-rail", page.ClassName);
        var rail = Assert.Single(document.QuerySelectorAll("aside"));
        Assert.Equal("page__rail hidden wide:block", rail.ClassName);
        Assert.Equal("Sidebar", rail.GetAttribute("aria-label"));
        Assert.NotNull(rail.QuerySelector("[data-test=rail-content]"));
    }

    [Fact]
    public async Task Every_script_is_a_module_and_a_required_script_is_printed_once_after_the_body_end_partials()
    {
        var (_, document) = await LoadAsync(LayoutProbePage.RoutePath + "?scripts=layout-probe,layout-probe-second,layout-probe");

        var scripts = document.QuerySelectorAll("script").Where(script => script.HasAttribute("src")).ToList();
        Assert.All(scripts, script => Assert.Equal("module", script.GetAttribute("type")));
        // Components such as the header may require scripts of their own; the probe scripts keep their order and appear once.
        Assert.Equal(
            ["/scripts/layout-probe.js", "/scripts/layout-probe-second.js"],
            scripts.Select(script => script.GetAttribute("src")!.Split('?')[0])
                .Where(source => source.StartsWith("/scripts/layout-probe", StringComparison.Ordinal)));
        Assert.Equal(scripts.Count, scripts.Select(script => script.GetAttribute("src")!.Split('?')[0]).Distinct(StringComparer.Ordinal).Count());
        Assert.All(scripts, script => Assert.Contains("?v=", script.GetAttribute("src"), StringComparison.Ordinal));
        Assert.Equal("script", document.Body!.LastElementChild!.LocalName);

        var lastBodyEndPartial = document.QuerySelector("[data-test=body-end-probe-second]")!;
        Assert.Equal(scripts[0], lastBodyEndPartial.NextElementSibling);
    }

    [Fact]
    public async Task Body_end_partials_are_rendered_in_path_order_without_editing_the_layout()
    {
        var (_, document) = await LoadAsync(LayoutProbePage.RoutePath);

        var first = document.QuerySelector("[data-test=body-end-probe-first]")!;
        var second = document.QuerySelector("[data-test=body-end-probe-second]")!;
        // Real body-end partials of features (for example the navigation drawer) may render between the toast region
        // and the probes; the probes still come after the toast region, next to each other, in path order.
        var toastRegion = document.QuerySelector("#toast-region")!;
        var bodyChildren = document.Body!.Children.ToList();
        Assert.True(bodyChildren.IndexOf(toastRegion) < bodyChildren.IndexOf(first));
        Assert.Equal(second, first.NextElementSibling);
    }

    [Fact]
    public async Task The_placeholder_regions_have_their_identifiers()
    {
        var (_, document) = await LoadAsync(LayoutProbePage.RoutePath);

        Assert.Equal("/", document.QuerySelector("header.site-header a")!.GetAttribute("href"));
        Assert.Equal("Site", document.QuerySelector("footer.site-footer > nav#site-navigation")!.GetAttribute("aria-label"));
        Assert.NotNull(document.QuerySelector("div#consent-banner"));
        var toastRegion = document.QuerySelector("div#toast-region")!;
        Assert.Equal("status", toastRegion.GetAttribute("role"));
        Assert.Equal("polite", toastRegion.GetAttribute("aria-live"));
    }

    [Fact]
    public async Task The_response_sets_no_cookie()
    {
        var (response, _) = await LoadAsync(LayoutProbePage.RoutePath + "?rail=1&scripts=layout-probe");

        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    private async Task<(HttpResponseMessage Response, IHtmlDocument Document)> LoadAsync(string path)
    {
        using var client = host.Factory.Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });
        var response = await client.GetAsync(path);
        var html = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"GET {path} returned {(int)response.StatusCode}: {html}");
        return (response, await new HtmlParser().ParseDocumentAsync(html));
    }

    // Body-end partials of real features (for example the navigation drawer dialog) are not part of the page skeleton
    // these tests describe; only the skeleton regions and the probe partials are compared.
    private static bool IsSkeletonOrProbeRegion(string region) =>
        region.Contains("body-end-probe", StringComparison.Ordinal) || !region.StartsWith("dialog", StringComparison.Ordinal);

    private static string Describe(IElement element)
    {
        if (element.GetAttribute("data-test") is { } testName)
        {
            return $"{element.LocalName}[{testName}]";
        }

        if (!string.IsNullOrEmpty(element.Id))
        {
            return $"{element.LocalName}#{element.Id}";
        }

        return string.IsNullOrEmpty(element.ClassName) ? element.LocalName : $"{element.LocalName}.{element.ClassName}";
    }

    /// <summary>One host for the class, with the two probe scripts in the web root.</summary>
    public sealed class Host : IDisposable
    {
        public LayoutWebApplicationFactory Factory { get; } = new("layout-probe", "layout-probe-second");

        public void Dispose() => Factory.Dispose();
    }
}
