using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.SearchResults;

/// <summary>Markup of the search results style guide cases (convention C6 of the DES task file).</summary>
public sealed class SearchResultsMarkupTests
{
    [Theory]
    [InlineData("search-results--results")]
    [InlineData("search-results--filtered-by-type")]
    [InlineData("search-results--empty")]
    [InlineData("search-results--long-query")]
    [InlineData("search-results--markup-in-query")]
    public async Task Every_case_has_exactly_one_heading(string caseName)
    {
        var stage = await LoadCaseAsync(caseName);

        Assert.Single(stage.QuerySelectorAll("h1.search-results__title"));
        Assert.Single(stage.QuerySelectorAll("h1"));
    }

    [Fact]
    public async Task Results_show_the_types_with_counts_the_cards_and_the_pagination()
    {
        var stage = await LoadCaseAsync("search-results--results");

        var tabs = stage.QuerySelectorAll("a.choice-control__link").Select(tab => tab.TextContent.Trim()).ToList();
        Assert.Equal(["All (42)", "Items (40)", "Articles (2)"], tabs);
        Assert.Equal("All (42)", stage.QuerySelector("a[aria-current='true'].choice-control__link")?.TextContent.Trim());
        Assert.Equal(3, stage.QuerySelectorAll(".item-grid > li, .headline-list > li").Length);
        Assert.Equal("/cs2/items/ak-47-redline/", stage.QuerySelector(".item-card a")?.GetAttribute("href"));
        Assert.NotEmpty(stage.QuerySelectorAll("nav a[href*='page=2']"));
    }

    [Fact]
    public async Task The_chosen_type_is_the_current_tab()
    {
        var stage = await LoadCaseAsync("search-results--filtered-by-type");

        Assert.Equal("Items (40)", stage.QuerySelector("a[aria-current='true'].choice-control__link")?.TextContent.Trim());
    }

    [Fact]
    public async Task Nothing_found_shows_three_suggestions_and_no_results()
    {
        var stage = await LoadCaseAsync("search-results--empty");

        Assert.Equal("No results for 'redline'", stage.QuerySelector("p.empty-state__title")?.TextContent);
        Assert.Equal(
            ["/cs2/", "/cs2/all-items/", "/cs2/cases/"],
            stage.QuerySelectorAll(".search-results__suggestions a").Select(link => link.GetAttribute("href")).ToList());
        Assert.Empty(stage.QuerySelectorAll(".item-grid, .choice-control"));
    }

    [Fact]
    public async Task Markup_in_the_query_is_text()
    {
        var stage = await LoadCaseAsync("search-results--markup-in-query");

        Assert.Equal("Results for '<b>x</b>'", stage.QuerySelector("h1")?.TextContent);
        Assert.Empty(stage.QuerySelectorAll("h1 b"));
    }

    private static async Task<AngleSharp.Dom.IElement> LoadCaseAsync(string caseName)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "search-results");
        return document.Case(caseName);
    }
}
