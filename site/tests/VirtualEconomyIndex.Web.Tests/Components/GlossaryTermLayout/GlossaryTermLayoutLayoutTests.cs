using System.Net;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using VirtualEconomyIndex.Web.Tests.Layout;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.GlossaryTermLayout;

/// <summary>
/// The layout rendered by a real page must have the same element structure and class names as the style guide example
/// (convention C11 of the DES task file).
/// </summary>
public sealed class GlossaryTermLayoutLayoutTests : IClassFixture<GlossaryTermLayoutLayoutTests.Host>
{
    private readonly Host host;

    public GlossaryTermLayoutLayoutTests(Host host)
    {
        this.host = host;
    }

    [Fact]
    public async Task The_page_renders_the_same_structure_as_the_full_example()
    {
        var pageFrame = await LoadPageFrameAsync(GlossaryTermLayoutProbePage.RoutePath);
        using var factory = new StyleGuideApplicationFactory();
        var exampleDocument = await StyleGuideDocument.LoadAsync(factory, "glossary-term-layout");
        var exampleFrame = exampleDocument.Case("glossary-term-layout--full").QuerySelector("div.glossary-term")!;

        Assert.Equal(Describe(exampleFrame), Describe(pageFrame));
    }

    [Fact]
    public async Task Without_a_live_example_the_page_has_no_live_example_section()
    {
        var pageFrame = await LoadPageFrameAsync(GlossaryTermLayoutProbePage.RoutePath + "?live=0");

        Assert.DoesNotContain(pageFrame.QuerySelectorAll("h2"), heading => heading.TextContent == "Live example");
        Assert.Equal(["Example", "Related terms", "Where you can see this"], pageFrame.QuerySelectorAll("h2").Select(heading => heading.TextContent).ToArray());
    }

    [Fact]
    public async Task Without_links_the_page_has_no_link_list_headings()
    {
        var pageFrame = await LoadPageFrameAsync(GlossaryTermLayoutProbePage.RoutePath + "?links=0");

        Assert.Equal(["Example", "Live example"], pageFrame.QuerySelectorAll("h2").Select(heading => heading.TextContent).ToArray());
        Assert.Empty(pageFrame.QuerySelectorAll("ul.glossary-term__links"));
    }

    private static string Describe(IElement element)
    {
        var classes = element.ClassName is { Length: > 0 } name ? "." + string.Join('.', name.Split(' ', StringSplitOptions.RemoveEmptyEntries)) : string.Empty;
        var children = element.Children.Select(Describe);
        return element.TagName.ToLowerInvariant() + classes + (element.Children.Length == 0 ? string.Empty : "(" + string.Join(" ", children) + ")");
    }

    private async Task<IElement> LoadPageFrameAsync(string path)
    {
        using var client = host.Factory.Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });
        var response = await client.GetAsync(path);
        var html = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"GET {path} returned {(int)response.StatusCode}: {html}");
        var document = await new HtmlParser().ParseDocumentAsync(html);
        return document.QuerySelector("div.glossary-term")!;
    }

    public sealed class Host : IDisposable
    {
        public LayoutWebApplicationFactory Factory { get; } = new();

        public void Dispose() => Factory.Dispose();
    }
}
