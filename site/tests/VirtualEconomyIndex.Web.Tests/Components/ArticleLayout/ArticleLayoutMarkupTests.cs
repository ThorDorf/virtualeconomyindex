using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.ArticleLayout;

/// <summary>Markup of the article layout style guide cases (convention C6 of the DES task file).</summary>
public sealed class ArticleLayoutMarkupTests
{
    [Theory]
    [InlineData("full")]
    [InlineData("without-update-date")]
    [InlineData("long-title")]
    [InlineData("contents-open-mobile")]
    public async Task Every_case_has_one_heading_one_no_skipped_level_and_no_script(string caseName)
    {
        var example = await LoadCaseAsync(caseName);
        var levels = example.QuerySelectorAll("div.article-layout h1, div.article-layout h2, div.article-layout h3")
            .Select(heading => heading.TagName[1] - '0')
            .ToList();

        Assert.Equal(1, levels[0]);
        Assert.Single(levels, level => level == 1);
        Assert.All(levels.Zip(levels.Skip(1)), pair => Assert.True(pair.Second - pair.First <= 1));
        Assert.Empty(example.QuerySelectorAll("script"));
    }

    [Fact]
    public async Task The_byline_links_to_the_author_and_prints_both_dates_as_time_elements()
    {
        var byline = (await LoadCaseAsync("full")).QuerySelector(".article-layout__byline")!;

        Assert.Equal("/authors/alex-example/", byline.QuerySelector("a")!.GetAttribute("href"));
        Assert.Equal(["2026-12-03", "2026-12-14"], byline.QuerySelectorAll("time").Select(time => time.GetAttribute("datetime")));
        Assert.Equal(["3 Dec 2026", "14 Dec 2026"], byline.QuerySelectorAll("time").Select(time => time.TextContent));
        var portrait = byline.QuerySelector("img")!;
        Assert.Equal(("40", "40", string.Empty), (portrait.GetAttribute("width"), portrait.GetAttribute("height"), portrait.GetAttribute("alt")));
    }

    [Fact]
    public async Task An_article_that_was_never_updated_has_one_date()
    {
        Assert.Single((await LoadCaseAsync("without-update-date")).QuerySelectorAll(".article-layout__byline time"));
    }

    [Fact]
    public async Task The_contents_block_is_closed_unless_opened_and_links_to_the_headings()
    {
        var closed = await LoadCaseAsync("full");

        Assert.False(closed.QuerySelector("nav.article-contents details")!.HasAttribute("open"));
        Assert.True((await LoadCaseAsync("contents-open-mobile")).QuerySelector("nav.article-contents details")!.HasAttribute("open"));
        Assert.Equal("On this page", closed.QuerySelector("nav.article-contents")!.GetAttribute("aria-label"));
        Assert.All(
            closed.QuerySelectorAll("nav.article-contents a"),
            link => Assert.NotNull(closed.QuerySelector("article.prose h2[id='" + link.GetAttribute("href")![1..] + "']")));
    }

    [Fact]
    public async Task The_related_page_is_a_button_and_the_sources_are_folded_away()
    {
        var example = await LoadCaseAsync("full");

        Assert.Equal("/learn/float-values-and-wear-explained/", example.QuerySelector(".article-layout__related a.article-layout__action")!.GetAttribute("href"));
        Assert.False(example.QuerySelector(".article-layout__sources details")!.HasAttribute("open"));
        Assert.All(example.QuerySelectorAll(".article-layout__sources a"), link => Assert.Equal("noopener", link.GetAttribute("rel")));
    }

    private static async Task<AngleSharp.Dom.IElement> LoadCaseAsync(string caseName)
    {
        using var factory = new StyleGuideApplicationFactory();
        return (await StyleGuideDocument.LoadAsync(factory, "article-layout")).Case("article-layout--" + caseName);
    }
}
