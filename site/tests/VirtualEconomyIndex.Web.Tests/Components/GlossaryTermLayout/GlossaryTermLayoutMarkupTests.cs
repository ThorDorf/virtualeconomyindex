using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.GlossaryTermLayout;

/// <summary>Markup of the glossary term layout style guide cases (convention C6 of the DES task file).</summary>
public sealed class GlossaryTermLayoutMarkupTests
{
    [Theory]
    [InlineData("glossary-term-layout--full")]
    [InlineData("glossary-term-layout--without-live-example")]
    [InlineData("glossary-term-layout--without-links")]
    [InlineData("glossary-term-layout--long-term")]
    public async Task Every_case_has_one_frame_with_the_prose_class_and_one_heading_one(string caseName)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "glossary-term-layout");

        var frame = Assert.Single(document.Case(caseName).QuerySelectorAll("div.glossary-term.prose"));
        Assert.Single(frame.QuerySelectorAll("h1"));
        Assert.Equal("NAV", frame.FirstElementChild!.TagName);
        Assert.True(frame.FirstElementChild.ClassList.Contains("breadcrumb"));
    }

    [Theory]
    [InlineData("glossary-term-layout--full")]
    [InlineData("glossary-term-layout--without-live-example")]
    [InlineData("glossary-term-layout--without-links")]
    [InlineData("glossary-term-layout--long-term")]
    public async Task The_definition_follows_the_heading_and_is_a_paragraph(string caseName)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "glossary-term-layout");

        var heading = document.Case(caseName).QuerySelector("h1")!;
        var definition = heading.NextElementSibling!;

        Assert.Equal("P", definition.TagName);
        Assert.True(definition.ClassList.Contains("glossary-term__definition"));
    }

    [Theory]
    [InlineData("glossary-term-layout--full", new[] { "Example", "Live example", "Related terms", "Where you can see this" })]
    [InlineData("glossary-term-layout--without-live-example", new[] { "Example", "Related terms", "Where you can see this" })]
    [InlineData("glossary-term-layout--without-links", new[] { "Example", "Live example" })]
    [InlineData("glossary-term-layout--long-term", new[] { "Example", "Live example", "Related terms", "Where you can see this" })]
    public async Task Every_section_starts_with_a_second_level_heading_and_no_heading_is_empty(string caseName, string[] expectedHeadings)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "glossary-term-layout");

        var headings = document.Case(caseName).QuerySelectorAll("section > h2");

        Assert.Equal(expectedHeadings, headings.Select(heading => heading.TextContent.Trim()).ToArray());
        Assert.All(document.Case(caseName).QuerySelectorAll("section"), section => Assert.Equal("H2", section.FirstElementChild!.TagName));
        Assert.All(headings, heading => Assert.False(string.IsNullOrWhiteSpace(heading.TextContent)));
        Assert.Equal(document.Case(caseName).QuerySelectorAll("section").Length, headings.Length);
    }

    [Fact]
    public async Task Related_terms_and_see_also_are_link_lists_with_their_urls()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "glossary-term-layout");

        var lists = document.Case("glossary-term-layout--full").QuerySelectorAll("ul.glossary-term__links");

        Assert.Equal(2, lists.Length);
        Assert.Equal(["/glossary/median-price/", "/glossary/reference-price/"], lists[0].QuerySelectorAll("a").Select(link => link.GetAttribute("href")!).ToArray());
        Assert.Equal(["/cs2/", "/indexes/vei-cs2-100/"], lists[1].QuerySelectorAll("a").Select(link => link.GetAttribute("href")!).ToArray());
    }

    [Fact]
    public async Task The_long_term_name_is_printed_whole_in_the_heading()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "glossary-term-layout");

        Assert.Equal(VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures.GlossaryTermLayoutFixtures.LongTermName, document.Case("glossary-term-layout--long-term").QuerySelector("h1")!.TextContent);
    }

    [Fact]
    public async Task The_layout_emits_no_script_and_no_structured_data()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "glossary-term-layout");

        Assert.Empty(document.Case("glossary-term-layout--full").QuerySelectorAll("script"));
        Assert.Empty(document.Case("glossary-term-layout--full").QuerySelectorAll("[itemtype], [itemprop]"));
    }
}
