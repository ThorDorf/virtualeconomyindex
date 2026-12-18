using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.Breadcrumb;

/// <summary>Markup of the breadcrumb style guide cases (convention C6 of the DES task file).</summary>
public sealed class BreadcrumbMarkupTests
{
    private static readonly string[] FiveLevelHrefs = ["/", "/cs2/", "/cs2/rifles/", "/cs2/rifles/ak-47/"];

    [Theory]
    [InlineData("breadcrumb--two-levels", 2)]
    [InlineData("breadcrumb--five-levels", 5)]
    [InlineData("breadcrumb--long-names", 3)]
    [InlineData("breadcrumb--mobile-overflow", 5)]
    [InlineData("breadcrumb--hover", 5)]
    [InlineData("breadcrumb--focus", 2)]
    public async Task Every_entry_is_an_item_of_one_navigation_list(string caseName, int expectedItems)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "breadcrumb");

        var navigation = document.Case(caseName).QuerySelector("nav.breadcrumb");

        Assert.NotNull(navigation);
        Assert.Equal("Breadcrumb", navigation.GetAttribute("aria-label"));
        Assert.Equal(expectedItems, navigation.QuerySelectorAll("ol.breadcrumb__list > li.breadcrumb__item").Length);
    }

    [Theory]
    [InlineData("breadcrumb--two-levels")]
    [InlineData("breadcrumb--five-levels")]
    [InlineData("breadcrumb--long-names")]
    [InlineData("breadcrumb--mobile-overflow")]
    [InlineData("breadcrumb--hover")]
    [InlineData("breadcrumb--focus")]
    public async Task Exactly_one_element_is_the_current_page_and_it_is_the_last_text_entry(string caseName)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "breadcrumb");

        var current = document.Case(caseName).QuerySelectorAll("[aria-current]");
        var items = document.Case(caseName).QuerySelectorAll("li.breadcrumb__item");

        var only = Assert.Single(current);
        Assert.Equal("page", only.GetAttribute("aria-current"));
        Assert.Equal("LI", only.TagName);
        Assert.Null(only.QuerySelector("a"));
        Assert.Same(items[^1], only);
    }

    [Fact]
    public async Task Earlier_entries_are_links_with_their_urls_and_the_last_entry_is_text()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "breadcrumb");

        var links = document.Case("breadcrumb--five-levels").QuerySelectorAll("nav.breadcrumb a.breadcrumb__link");

        Assert.Equal(4, links.Length);
        Assert.Equal(FiveLevelHrefs, links.Select(link => link.GetAttribute("href")).ToArray());
        Assert.Equal("AK-47 | Redline (Field-Tested)", document.Case("breadcrumb--five-levels").QuerySelector("[aria-current]")?.TextContent);
    }

    [Fact]
    public async Task The_component_emits_no_structured_data()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "breadcrumb");

        Assert.Empty(document.Case("breadcrumb--five-levels").QuerySelectorAll("script"));
        Assert.Empty(document.Case("breadcrumb--five-levels").QuerySelectorAll("[itemtype], [itemprop]"));
    }

    [Fact]
    public async Task An_empty_trail_renders_nothing()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "breadcrumb");

        Assert.Empty(document.Case("breadcrumb--empty").QuerySelectorAll("*"));
        Assert.Empty(document.Case("breadcrumb--empty").TextContent.Trim());
    }

    [Fact]
    public async Task The_longest_example_name_is_sixty_characters()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "breadcrumb");

        var longest = document.Case("breadcrumb--long-names").QuerySelector("[aria-current]")?.TextContent;

        Assert.Equal(60, longest?.Length ?? 0);
    }

    [Fact]
    public async Task The_forced_hover_and_focus_cases_mark_their_stage()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "breadcrumb");

        Assert.Equal("hover", document.Case("breadcrumb--hover").GetAttribute("data-force-state"));
        Assert.Equal("focus", document.Case("breadcrumb--focus").GetAttribute("data-force-state"));
    }
}
