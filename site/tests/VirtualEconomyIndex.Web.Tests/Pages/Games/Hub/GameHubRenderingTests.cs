using System.Net;
using AngleSharp.Dom;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Tests.Pages.Games.Hub;

/// <summary>The game hub rendered by the real Web host with fake read models and no database (WEB-017 acceptance).</summary>
public sealed class GameHubRenderingTests
{
    private const string Path = "/sample-game/";

    [Fact]
    public async Task The_hub_shows_the_tiles_the_chart_the_categories_and_the_introduction()
    {
        using var host = new HubTestHost(HubSamples.Hub(), HubSamples.IndexPage());

        var document = await host.GetAsync(Path);

        Assert.Equal("Sample Game skin prices", Assert.Single(document.QuerySelectorAll("h1")).TextContent.Trim());
        Assert.Equal(
            ["Market capitalisation", "Sample Index", "Items tracked"],
            document.QuerySelectorAll("main dl.statistic-grid dt").Select(Label).ToList());
        Assert.Contains("$4.21B", document.QuerySelector("main dl.statistic-grid")!.TextContent, StringComparison.Ordinal);
        Assert.Contains("1,044.50", document.QuerySelector("main dl.statistic-grid")!.TextContent, StringComparison.Ordinal);

        var chart = Assert.Single(document.QuerySelectorAll("main .index-chart"));
        Assert.Contains("Base 1,000.00 on 18 Sep 2026.", chart.TextContent, StringComparison.Ordinal);
        Assert.Equal(
            ["/indexes/sample-index/#constituents", "/methodology/sample-index/"],
            chart.QuerySelectorAll(".index-chart__footer a").Select(Address).ToList());

        var words = document.QuerySelector("#introduction-heading")!.ParentElement!.QuerySelectorAll("p")
            .SkipLast(1)
            .Sum(paragraph => paragraph.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length);
        Assert.InRange(words, 150, 250);
        Assert.NotNull(document.QuerySelector("main a[href='/sample-game/all-items/']"));
        Assert.DoesNotContain("{0}", document.Body!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_game_without_an_index_opens_with_the_item_that_rose_most()
    {
        using var host = new HubTestHost(
            HubSamples.Hub(indexes: [], capitalisation: []),
            items: [Rising("First", 20m), Rising("Second", 8m), Rising("Fallen", -3m)]);

        var document = await host.GetAsync(Path);

        var stage = Assert.Single(document.QuerySelectorAll("main [data-stage]"));
        Assert.Equal("Sample Game skin prices", Text(stage.QuerySelector("h1")!));
        Assert.Contains("First, up most this week", stage.TextContent, StringComparison.Ordinal);
        Assert.NotNull(stage.QuerySelector("a[href='/sample-game/items/first/']"));
        Assert.Equal(["/sample-game/items/second/"], document.QuerySelectorAll("a.item-graph-tile").Select(Address));
        Assert.Single(document.QuerySelectorAll("h1"));
    }

    [Fact]
    public async Task A_game_without_an_index_where_nothing_rose_has_the_plain_heading()
    {
        using var host = new HubTestHost(HubSamples.Hub(indexes: [], capitalisation: []), items: [Rising("Fallen", -3m)]);

        var document = await host.GetAsync(Path);

        Assert.Empty(document.QuerySelectorAll("main [data-stage]"));
        Assert.Single(document.QuerySelectorAll("h1"));
    }

    private static ItemListItemReadModel Rising(string name, decimal changePercent7Days) => new(
        name,
        name.ToLowerInvariant(),
        null,
        null,
        null,
        null,
        new PriceReadModel(12m, "USD", null, null, new DateTime(2026, 12, 20, 14, 0, 0, DateTimeKind.Utc)),
        null,
        changePercent7Days,
        null,
        1,
        1,
        12m,
        []);

    [Fact]
    public async Task Every_category_card_links_to_a_path_of_the_read_model_or_a_fixed_path()
    {
        using var host = new HubTestHost(
            HubSamples.Hub(),
            HubSamples.IndexPage(),
            settings: new Dictionary<string, string?> { ["GameHub:GamesWithCases:0"] = HubSamples.GameSlug });

        var document = await host.GetAsync(Path);

        var cards = document.QuerySelector("#categories-heading")!.ParentElement!.QuerySelectorAll("li");
        Assert.Equal(
            ["/sample-game/rifles/", "/sample-game/knives/", "/sample-game/cases/", "/sample-game/collections/"],
            cards.Select(card => Address(card.QuerySelector("a")!)).ToList());
        Assert.Contains("40 items", cards[0].TextContent, StringComparison.Ordinal);
        Assert.Contains("1 item", cards[1].TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("1 items", cards[1].TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_header_shows_items_as_current_when_the_hub_is_the_header_game()
    {
        using var host = new HubTestHost(
            HubSamples.Hub(),
            HubSamples.IndexPage(),
            settings: new Dictionary<string, string?> { ["GameHub:HeaderGameSlug"] = HubSamples.GameSlug });

        var document = await host.GetAsync(Path);

        var link = document.QuerySelectorAll("header a[aria-current]").First(anchor => Text(anchor) == "Items");
        Assert.Equal(Path, Address(link));
        Assert.NotNull(document.QuerySelector("footer a[href='/sample-game/rifles/']"));
    }

    [Fact]
    public async Task The_page_has_the_metadata_of_the_game_hub_row()
    {
        using var host = new HubTestHost(HubSamples.Hub(), HubSamples.IndexPage());

        var document = await host.GetAsync(Path);

        Assert.StartsWith("SG Skin Prices and Market Indexes", document.Title, StringComparison.Ordinal);
        Assert.EndsWith(Path, document.QuerySelector("link[rel='canonical']")!.GetAttribute("href"), StringComparison.Ordinal);
        Assert.StartsWith("index", document.QuerySelector("meta[name='robots']")!.GetAttribute("content"), StringComparison.Ordinal);
        Assert.Contains("BreadcrumbList", document.QuerySelector("script[type='application/ld+json']")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Without_an_index_or_capitalisation_the_hub_has_no_chart_and_no_empty_tile()
    {
        using var host = new HubTestHost(HubSamples.Hub(indexes: [], capitalisation: []));

        var document = await host.GetAsync(Path);

        Assert.Empty(document.QuerySelectorAll("main .index-chart"));
        Assert.Equal(["Items tracked"], document.QuerySelectorAll("main dl.statistic-grid dt").Select(Label).ToList());
    }

    [Fact]
    public async Task An_index_whose_page_is_hidden_has_no_chart()
    {
        using var host = new HubTestHost(HubSamples.Hub(), HubSamples.IndexPage(state: IndexState.Hidden));

        var document = await host.GetAsync(Path);

        Assert.Empty(document.QuerySelectorAll("main .index-chart"));
    }

    [Fact]
    public async Task The_market_capitalisation_index_gets_no_index_tile_and_no_chart()
    {
        var indexes = new[] { new GameHubIndexReadModel(HubSamples.MarketCapitalisationSlug, "Capitalisation Index", 4_210_000_000m, null, null) };
        using var host = new HubTestHost(HubSamples.Hub(indexes), HubSamples.IndexPage(HubSamples.MarketCapitalisationSlug));

        var document = await host.GetAsync(Path);

        Assert.Equal(["Market capitalisation", "Items tracked"], document.QuerySelectorAll("main dl.statistic-grid dt").Select(Label).ToList());
        Assert.Empty(document.QuerySelectorAll("main .index-chart"));
    }

    [Theory]
    [InlineData("/sample-game/", HttpStatusCode.OK)]
    [InlineData("/sample-game/?range=30-days", HttpStatusCode.OK)]
    [InlineData("/sample-game/?range=1-year", HttpStatusCode.NotFound)]
    [InlineData("/unknown-game/", HttpStatusCode.NotFound)]
    public async Task Only_a_released_game_and_an_open_range_are_found(string path, HttpStatusCode expected)
    {
        using var host = new HubTestHost(HubSamples.Hub(), HubSamples.IndexPage());

        Assert.Equal(expected, await host.GetStatusAsync(path));
    }

    /// <summary>The label of a tile without its methodology link.</summary>
    private static string Label(IElement term) => term.TextContent.Trim();

    private static string Text(IElement element) => element.TextContent.Trim();

    private static string? Address(IElement element) => element.GetAttribute("href");
}
