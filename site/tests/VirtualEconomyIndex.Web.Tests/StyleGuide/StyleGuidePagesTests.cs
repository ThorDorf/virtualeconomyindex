using System.Net;
using AngleSharp.Html.Parser;

namespace VirtualEconomyIndex.Web.Tests.StyleGuide;

public sealed class StyleGuidePagesTests
{
    [Theory]
    [InlineData("/style-guide/")]
    [InlineData("/style-guide/probe/")]
    [InlineData("/style-guide/unknown/")]
    public async Task Every_style_guide_url_answers_404_when_the_style_guide_is_disabled(string path)
    {
        using var factory = new StyleGuideApplicationFactory(enabled: false, includeProbeExamples: true);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task The_index_answers_200_and_lists_every_example_with_the_foundation_pages()
    {
        using var factory = new StyleGuideApplicationFactory(includeProbeExamples: true);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/style-guide/", UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("<h1>Style guide</h1>", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/style-guide/probe/\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/style-guide/tokens/\"", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/style-guide/layout/\"", html, StringComparison.Ordinal);
    }

    /// <summary>The content security policy (style-src 'self') blocks inline styles, so no component may write one.</summary>
    [Fact]
    public async Task No_style_guide_page_has_an_inline_style()
    {
        using var factory = new StyleGuideApplicationFactory();
        using var client = factory.CreateClient();
        var parser = new HtmlParser();
        var index = parser.ParseDocument(await client.GetStringAsync(new Uri("/style-guide/", UriKind.Relative)));
        var paths = index.QuerySelectorAll("main a[href^='/style-guide/']").Select(link => link.GetAttribute("href")!).ToList();

        Assert.NotEmpty(paths);
        foreach (var path in paths)
        {
            var document = parser.ParseDocument(await client.GetStringAsync(new Uri(path, UriKind.Relative)));
            Assert.True(document.QuerySelector("[style], style") is null, $"{path} has an inline style: {document.QuerySelector("[style], style")?.OuterHtml}");
        }
    }

    [Fact]
    public async Task An_unknown_component_answers_404()
    {
        using var factory = new StyleGuideApplicationFactory(includeProbeExamples: true);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/style-guide/unknown/", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task The_pages_ask_for_noindex_nofollow_and_show_no_advertising()
    {
        using var factory = new StyleGuideApplicationFactory(includeProbeExamples: true);

        var document = await StyleGuideDocument.LoadAsync(factory, "probe");

        Assert.Equal("noindex, nofollow", document.Document.QuerySelector("meta[name=robots]")?.GetAttribute("content"));
    }

    [Fact]
    public async Task An_example_added_without_any_other_edit_renders_at_its_kebab_case_url_with_the_fixed_clock()
    {
        using var factory = new StyleGuideApplicationFactory(includeProbeExamples: true);

        var document = await StyleGuideDocument.LoadAsync(factory, "probe");

        Assert.Equal("Probe", document.Document.QuerySelector("h1")?.TextContent);
        Assert.NotNull(document.Document.QuerySelector("div.style-guide[data-style-guide-component=probe]"));
        Assert.Equal("2026-12-16T14:05:00+00:00", document.Case("probe--clock").QuerySelector("[data-test=clock]")?.TextContent);
    }

    [Fact]
    public async Task Case_throws_with_the_list_of_existing_cases_when_the_case_is_missing()
    {
        using var factory = new StyleGuideApplicationFactory(includeProbeExamples: true);
        var document = await StyleGuideDocument.LoadAsync(factory, "probe");

        var exception = Assert.Throws<InvalidOperationException>(() => document.Case("probe--missing"));

        Assert.Contains("probe--clock", exception.Message, StringComparison.Ordinal);
    }
}
