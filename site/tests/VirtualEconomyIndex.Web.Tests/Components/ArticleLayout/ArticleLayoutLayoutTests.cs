using System.Net;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using VirtualEconomyIndex.Web.Tests.Layout;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.ArticleLayout;

/// <summary>
/// The layout rendered by a real page must have the same element structure and class names as the style guide example
/// (convention C11 of the DES task file).
/// </summary>
public sealed class ArticleLayoutLayoutTests : IClassFixture<ArticleLayoutLayoutTests.Host>
{
    private readonly Host host;

    public ArticleLayoutLayoutTests(Host host)
    {
        this.host = host;
    }

    [Fact]
    public async Task The_page_renders_the_same_structure_as_the_full_example()
    {
        var page = await LoadPageAsync(ArticleLayoutProbePage.RoutePath);
        using var factory = new StyleGuideApplicationFactory();
        var example = await StyleGuideDocument.LoadAsync(factory, "article-layout");

        Assert.Equal(
            Describe(example.Case("article-layout--full").QuerySelector("div.article-layout")!),
            Describe(page.QuerySelector("main div.article-layout")!));
    }

    [Fact]
    public async Task The_page_sits_inside_the_site_layout_and_repeats_the_contents_in_the_rail()
    {
        var page = await LoadPageAsync(ArticleLayoutProbePage.RoutePath);

        Assert.NotNull(page.QuerySelector("a.skip-link"));
        Assert.Single(page.QuerySelectorAll("h1"));
        var railLinks = page.QuerySelectorAll("aside.page__rail nav.article-contents a").Select(link => link.GetAttribute("href"));
        Assert.Equal(["#which-prices-count", "#why-the-median"], railLinks);
        Assert.Empty(page.QuerySelectorAll("main script"));
    }

    [Fact]
    public async Task Without_headings_there_is_no_contents_block_and_no_rail()
    {
        var page = await LoadPageAsync(ArticleLayoutProbePage.RoutePath + "?headings=0");

        Assert.Empty(page.QuerySelectorAll("nav.article-contents"));
        Assert.Null(page.QuerySelector("aside.page__rail"));
    }

    [Fact]
    public async Task The_optional_sections_are_printed_in_the_byline_and_at_the_end()
    {
        var page = await LoadPageAsync(ArticleLayoutProbePage.RoutePath + "?details=1");

        Assert.NotNull(page.QuerySelector(".article-layout__byline #probe-byline"));
        Assert.Equal("probe-after", page.QuerySelector("div.article-layout")!.NextElementSibling!.Id);
    }

    private static string Describe(IElement element)
    {
        var classes = string.IsNullOrEmpty(element.ClassName) ? string.Empty : "." + string.Join('.', element.ClassList);
        return element.TagName.ToLowerInvariant() + classes
            + (element.Children.Length == 0 ? string.Empty : "(" + string.Join(" ", element.Children.Select(Describe)) + ")");
    }

    private async Task<IHtmlDocument> LoadPageAsync(string path)
    {
        using var client = host.Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });
        var response = await client.GetAsync(new Uri(path, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"GET {path} returned {(int)response.StatusCode}: {html}");
        return await new HtmlParser().ParseDocumentAsync(html);
    }

    public sealed class Host : IDisposable
    {
        private readonly LayoutWebApplicationFactory application = new();

        public WebApplicationFactory<Program> Factory => application.Factory;

        public void Dispose() => application.Dispose();
    }
}
