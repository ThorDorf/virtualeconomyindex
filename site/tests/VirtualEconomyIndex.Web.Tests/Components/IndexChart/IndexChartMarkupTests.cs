using VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.IndexChart;

public sealed class IndexChartMarkupTests
{
    [Fact]
    public async Task The_component_holds_the_price_chart_and_a_footer_and_nothing_else()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "index-chart");

        var root = document.Case("index-chart--default").QuerySelector("div.index-chart");

        Assert.NotNull(root);
        Assert.Equal(["figure.price-chart", "p.index-chart__footer"], root.Children.Select(child => $"{child.LocalName}.{child.ClassName}"));
        Assert.Equal(IndexChartFixtures.SeriesUrl, root.Children[0].GetAttribute("data-series-url"));
    }

    [Fact]
    public async Task Every_value_prints_with_two_decimal_places_and_no_currency()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "index-chart");

        var stage = document.Case("index-chart--default");
        var closes = stage.QuerySelectorAll(".price-chart__data tbody td.numeric");

        Assert.Equal("1,044.50", stage.QuerySelector(".price-chart__last-label")?.TextContent);
        Assert.Equal(90, closes.Length);
        Assert.All(closes, cell => Assert.Matches(@"^1,0\d\d\.\d\d$", cell.TextContent.Trim()));
    }

    [Theory]
    [InlineData("default")]
    [InlineData("locked-ranges")]
    [InlineData("empty")]
    public async Task The_footer_has_the_base_statement_and_the_two_links(string caseName)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "index-chart");

        var footer = document.Case($"index-chart--{caseName}").QuerySelector("p.index-chart__footer");

        Assert.NotNull(footer);
        Assert.Contains(IndexChartFixtures.BaseStatement, footer.TextContent, StringComparison.Ordinal);
        Assert.Equal(
            [("Constituents", IndexChartFixtures.ConstituentsUrl), ("Methodology", IndexChartFixtures.MethodologyUrl)],
            footer.QuerySelectorAll("a").Select(link => (link.TextContent, link.GetAttribute("href")!)));
    }

    [Fact]
    public async Task Locked_ranges_link_to_pricing()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "index-chart");

        var locked = document.Case("index-chart--locked-ranges").QuerySelectorAll("a.range-buttons__locked");

        Assert.Equal(2, locked.Length);
        Assert.All(locked, link => Assert.Equal("/pricing/", link.GetAttribute("href")));
    }

    [Fact]
    public async Task Too_little_history_shows_the_empty_state_of_the_price_chart()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "index-chart");

        var stage = document.Case("index-chart--empty");

        Assert.NotNull(stage.QuerySelector(".price-chart__frame[data-state='empty']"));
        Assert.Null(stage.QuerySelector("svg.price-chart__plot"));
    }
}
