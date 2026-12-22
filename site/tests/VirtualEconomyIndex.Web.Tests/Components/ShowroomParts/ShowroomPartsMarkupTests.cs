using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.ShowroomParts;

/// <summary>Markup of the choice control, picture navigation, sentence menu and item graph tile, from their style guide cases.</summary>
public sealed class ShowroomPartsMarkupTests
{
    [Fact]
    public async Task A_stage_leaves_out_what_the_page_does_not_have()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "stage");

        var full = document.Case("stage--picture").QuerySelector("[data-stage]")!;
        Assert.Equal("AK-47 | Redline", full.QuerySelector("h2")!.TextContent.Trim());
        Assert.Equal("1", full.GetAttribute("data-item-tint"));
        Assert.NotNull(full.QuerySelector("img"));
        Assert.Equal("$", full.QuerySelector(".stage-graph")!.GetAttribute("data-prefix"));

        var nameOnly = document.Case("stage--name-only").QuerySelector("[data-stage]")!;
        Assert.Empty(nameOnly.QuerySelectorAll("img, svg, .price-display, a, nav, [data-stage-note]"));
        Assert.Equal(["Home", "Indexes", "CS2 100"], document.Case("stage--trail").QuerySelectorAll("[data-stage] nav li").Select(entry => entry.TextContent.Trim()));
        Assert.Equal(2, document.Case("stage--pair").QuerySelectorAll(".stage-pair > [data-stage]").Length);
    }

    [Fact]
    public async Task A_share_bar_is_as_wide_as_its_share_and_a_link_only_with_an_address()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "share-bars");

        var links = document.Case("share-bars--links");
        Assert.Equal(["46.2%", "31.5%", "0%"], links.QuerySelectorAll("rect").Select(bar => bar.GetAttribute("width")));
        Assert.Equal(3, links.QuerySelectorAll("a[href]").Length);
        Assert.Empty(document.Case("share-bars--without-links").QuerySelectorAll("a, [style]"));
    }

    [Fact]
    public async Task Choices_are_plain_links_and_only_the_chosen_one_is_marked()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "choice-control");

        var links = document.Case("choice-control--range").QuerySelectorAll("nav[aria-label='Time range'] a[href]");

        Assert.Equal(["1W", "1M", "3M", "1Y"], links.Select(link => link.TextContent));
        Assert.Equal("3M", Assert.Single(links, link => link.HasAttribute("aria-current")).TextContent);
        Assert.Empty(document.Case("choice-control--none-current").QuerySelectorAll("[aria-current]"));
    }

    [Fact]
    public async Task A_category_without_a_picture_keeps_its_name_and_shows_no_broken_picture()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "picture-navigation");

        var links = document.Case("picture-navigation--missing-picture").QuerySelectorAll("a");

        Assert.Equal(["Knives", "Charms", "Cases"], links.Select(link => link.TextContent.Trim()));
        Assert.Empty(links[1].QuerySelectorAll("img, svg"));
        Assert.All(links[0].QuerySelectorAll("img"), image => Assert.Equal(string.Empty, image.GetAttribute("alt")));
    }

    [Fact]
    public async Task A_sentence_menu_opens_without_a_script_and_shows_the_price_of_the_entries_that_are_not_chosen()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "sentence-menu");

        var menu = document.Case("sentence-menu--closed").QuerySelectorAll("details.sentence-menu")[1];

        Assert.Equal("Item: a Glove Case", menu.QuerySelector("summary")?.TextContent.Trim());
        Assert.Equal(4, menu.QuerySelectorAll("a[href]").Length);
        Assert.Equal(["$31.20", "$12,450.00", "$2.10"], menu.QuerySelectorAll(".sentence-menu__detail").Select(detail => detail.TextContent));
    }

    [Theory]
    [InlineData("item-graph-tile--gain", "$32.10", "▲ +2.9%", 1, 1)]
    [InlineData("item-graph-tile--missing-picture", "$32.10", "▲ +2.9%", 0, 1)]
    [InlineData("item-graph-tile--value-text", "1,044.50", "▲ +2.9%", 0, 1)]
    [InlineData("item-graph-tile--missing-graph", "$32.10", "", 1, 0)]
    [InlineData("item-graph-tile--missing-price", "No price yet", "", 1, 0)]
    public async Task A_tile_leaves_out_what_is_missing(string caseName, string price, string change, int pictures, int graphs)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "item-graph-tile");

        var tile = Assert.Single(document.Case(caseName).QuerySelectorAll("a.item-graph-tile"));
        var figures = tile.QuerySelectorAll(".item-graph-tile__figures > span").Select(figure => figure.TextContent.Trim()).ToList();

        Assert.Equal(price, figures[0]);
        Assert.Equal(change, figures.ElementAtOrDefault(1) ?? string.Empty);
        Assert.Equal(pictures, tile.QuerySelectorAll("img").Length);
        Assert.Equal(graphs, tile.QuerySelectorAll("svg.item-graph-tile__graph").Length);
        Assert.Empty(tile.QuerySelectorAll("[style], .item-image--missing"));
    }

    [Fact]
    public void A_hue_outside_the_wheel_is_refused_and_a_missing_one_is_neutral()
    {
        Assert.Equal("none", ItemTintColour.AttributeValue(null));
        Assert.Equal("11", ItemTintColour.AttributeValue(11));
        Assert.Throws<ArgumentOutOfRangeException>(() => ItemTintColour.AttributeValue(ItemTintColour.HueCount));
        Assert.Throws<ArgumentOutOfRangeException>(() => ItemTintColour.AttributeValue(-1));
    }
}
