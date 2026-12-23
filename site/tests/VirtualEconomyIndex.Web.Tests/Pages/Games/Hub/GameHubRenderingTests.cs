using System.Net;
using AngleSharp.Dom;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Pricing;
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
            ["Value listed for sale", "Sample Index", "Items tracked"],
            document.QuerySelectorAll("main dl.statistic-grid dt").Select(Label).ToList());
        Assert.Contains("$4.21B", document.QuerySelector("main dl.statistic-grid")!.TextContent, StringComparison.Ordinal);
        Assert.Contains("1,044.50", document.QuerySelector("main dl.statistic-grid")!.TextContent, StringComparison.Ordinal);

        var stage = document.QuerySelector("main [data-stage]")!;
        Assert.Equal("Sample Index", stage.QuerySelector("h2")!.TextContent.Trim());
        Assert.Contains("Base 1,000.00 on 18 Sep 2026.", stage.TextContent, StringComparison.Ordinal);
        Assert.NotNull(stage.QuerySelector(".stage-graph"));
        Assert.Equal("/indexes/sample-index/", Address(stage.QuerySelector("a.item-stage__button")!));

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

        var stage = Assert.Single(document.QuerySelectorAll("main [data-stage]:has(h1)"));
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

        Assert.Empty(document.QuerySelectorAll("main [data-stage]:has(h1)"));
        Assert.Single(document.QuerySelectorAll("h1"));
    }

    [Theory]
    [InlineData("true", 0, new[] { "/sample-game/items/first/", "/sample-game/items/second/" })]
    [InlineData("false", 1, new[] { "/sample-game/items/second/" })]
    public async Task A_game_about_carrying_goods_opens_with_the_best_trip_and_every_rising_item_stands_below(string opensPage, int stageCount, string[] tiles)
    {
        const string Settings = "RouteMaps:Games:" + HubSamples.GameSlug + ":";
        using var host = new HubTestHost(
            HubSamples.Hub(indexes: [], capitalisation: []),
            items: [Rising("First", 20m), Rising("Second", 8m)],
            settings: new Dictionary<string, string?>
            {
                [Settings + "OpensPage"] = opensPage,
                [Settings + "SellsByOffer"] = "true",
                [Settings + "Width"] = "100",
                [Settings + "Height"] = "100",
                [Settings + "Hubs:North:X"] = "10",
                [Settings + "Hubs:North:Y"] = "10",
                [Settings + "Hubs:South:X"] = "90",
                [Settings + "Hubs:South:Y"] = "90",
            },
            addServices: services =>
            {
                services.RemoveAll<ITradeRouteQuery>();
                services.AddScoped<ITradeRouteQuery, OneRoute>();
                services.RemoveAll<IMarketplaceComparisonQuery>();
                services.AddScoped<IMarketplaceComparisonQuery, TwoCities>();
            });

        var document = await host.GetAsync(Path);

        Assert.Single(document.QuerySelectorAll("h1"));
        Assert.Contains("Carried Good", document.QuerySelector("main")!.TextContent, StringComparison.Ordinal);
        Assert.Equal(stageCount, document.QuerySelectorAll("main [data-stage]:has(h1)").Length);
        Assert.Equal(tiles, document.QuerySelectorAll("a.item-graph-tile").Select(Address));
    }

    private sealed class OneRoute : ITradeRouteQuery
    {
        public Task<IReadOnlyList<TradeRouteReadModel>> GetBestAsync(string gameSlug, decimal saleTaxPercent, int minimumQuantity, TradeRouteRules rules, int count, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TradeRouteReadModel>>(
                [new(1, "Carried Good", "/sample-game/items/carried-good/", "North", "North", 100m, "South", "South", 200m, 100m, null)]);
    }

    private sealed class TwoCities : IMarketplaceComparisonQuery
    {
        public Task<MarketplaceComparisonReadModel?> GetAsync(int variantIdentifier, CancellationToken cancellationToken) =>
            Task.FromResult<MarketplaceComparisonReadModel?>(new(variantIdentifier, [Row("North", 100m), Row("South", 200m)]));

        private static MarketplaceComparisonRowReadModel Row(string name, decimal ask) =>
            new(1, name, name, name, default, new PriceReadModel(ask, "USD", name, name, DateTime.UtcNow), null, null, 10, null, null, false, null, PriceFreshness.Current, null);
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
            marketItems: [HubSamples.MarketItem(1)],
            settings: new Dictionary<string, string?> { ["GameHub:GamesWithCases:0"] = HubSamples.GameSlug });

        var document = await host.GetAsync(Path);

        var links = document.QuerySelectorAll(".picture-navigation a");
        Assert.Equal(
            ["/sample-game/rifles/", "/sample-game/knives/", "/sample-game/cases/", "/sample-game/collections/"],
            links.Select(Address).ToList());
        Assert.NotNull(links[0].QuerySelector("img"));
        Assert.Null(links[1].QuerySelector("img"));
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

        Assert.Empty(document.QuerySelectorAll("main .stage-graph"));
        Assert.Equal(["Items tracked"], document.QuerySelectorAll("main dl.statistic-grid dt").Select(Label).ToList());
    }

    [Fact]
    public async Task An_index_whose_page_is_hidden_has_no_chart()
    {
        using var host = new HubTestHost(HubSamples.Hub(), HubSamples.IndexPage(state: IndexState.Hidden));

        var document = await host.GetAsync(Path);

        Assert.Empty(document.QuerySelectorAll("main .stage-graph"));
    }

    [Fact]
    public async Task The_market_capitalisation_index_gets_no_index_tile_and_no_chart()
    {
        var indexes = new[] { new GameHubIndexReadModel(HubSamples.MarketCapitalisationSlug, "Capitalisation Index", 4_210_000_000m, null, null) };
        using var host = new HubTestHost(HubSamples.Hub(indexes), HubSamples.IndexPage(HubSamples.MarketCapitalisationSlug));

        var document = await host.GetAsync(Path);

        Assert.Equal(["Value listed for sale", "Items tracked"], document.QuerySelectorAll("main dl.statistic-grid dt").Select(Label).ToList());
        Assert.Empty(document.QuerySelectorAll("main .stage-graph"));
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

    [Fact]
    public async Task The_market_map_colours_the_tiles_by_the_chosen_range_and_the_budget_row_runs_from_cheap_to_expensive()
    {
        var items = Enumerable.Range(1, 30).Select(rank => HubSamples.MarketItem(rank, change7: rank == 1 ? -9m : 1m, change90: rank == 1 ? 4m : 0m)).ToArray();
        using var host = new HubTestHost(HubSamples.Hub(), marketItems: items);

        var quarter = await host.GetAsync(Path);
        var week = await host.GetAsync(Path + "?range=7-days");

        Assert.Equal(27, quarter.QuerySelectorAll(".market-map__tile").Length);
        Assert.Equal("2", quarter.QuerySelector(".market-map__tile")!.GetAttribute("data-change-step"));
        Assert.Equal("-3", week.QuerySelector(".market-map__tile")!.GetAttribute("data-change-step"));
        Assert.Equal(["/sample-game/?range=7-days", Path], quarter.QuerySelectorAll(".market-map .choice-control a").Select(Address).ToList());
        var prices = quarter.QuerySelectorAll(".budget-row__price").Select(Text).ToList();
        Assert.Equal(24, prices.Count);
        Assert.Equal("$970.00", prices[0]);
        Assert.Equal("$999.00", prices[^1]);
        Assert.Equal("What does your budget buy?", Text(quarter.QuerySelector("#budget-heading")!));
    }

    [Fact]
    public async Task Quick_choices_lead_to_an_item_of_about_that_price_and_the_price_stands_in_for_a_missing_picture()
    {
        var items = Enumerable.Range(1, 40).Select(rank => HubSamples.MarketItem(rank * 24) with { ImageSourceUrl = null }).ToArray();
        using var host = new HubTestHost(HubSamples.Hub(), marketItems: items, settings: new Dictionary<string, string?>
        {
            [$"GameHub:BudgetQuickPrices:{HubSamples.GameSlug}:0"] = "50",
            [$"GameHub:BudgetQuickPrices:{HubSamples.GameSlug}:1"] = "500",
            [$"GameHub:BudgetQuickPrices:{HubSamples.GameSlug}:2"] = "90000",
        });

        var document = await host.GetAsync(Path);

        // Nothing costs about 90,000, so that choice is left out.
        var choices = document.QuerySelectorAll(".budget-row__choice");
        Assert.Equal(["$50.00", "$500.00"], choices.Select(Text).ToList());
        Assert.Equal(["$40.00", "$496.00"], choices.Select(choice => Text(document.QuerySelector(Address(choice) + " .budget-row__price")!)).ToList());
        Assert.Equal("$496.00", Text(document.QuerySelector("[data-start=true] .budget-row__figure")!));
        Assert.Empty(document.QuerySelectorAll(".budget-row img"));
    }

    [Fact]
    public async Task A_category_without_a_picture_shows_its_most_expensive_item()
    {
        using var host = new HubTestHost(HubSamples.Hub());

        var cards = (await host.GetAsync(Path)).QuerySelectorAll("section[aria-labelledby=categories-heading] .item-card");

        Assert.Equal("$1,234.00", Text(cards[0].QuerySelector(".category-card__price")!));
        Assert.Contains("Rifle | Gold Finish", cards[0].TextContent, StringComparison.Ordinal);
        Assert.Null(cards[1].QuerySelector(".category-card__price"));
    }

    [Fact]
    public async Task A_young_price_history_shows_the_longest_range_it_has_and_none_shows_the_picture_colours()
    {
        using var young = new HubTestHost(HubSamples.Hub(), marketItems: Enumerable.Range(1, 12).Select(rank => HubSamples.MarketItem(rank, change7: 5m)).ToArray());
        using var fresh = new HubTestHost(HubSamples.Hub(), marketItems: Enumerable.Range(1, 12).Select(rank => HubSamples.MarketItem(rank)).ToArray());

        var youngPage = await young.GetAsync(Path);
        var freshPage = await fresh.GetAsync(Path);

        Assert.All(youngPage.QuerySelectorAll(".market-map__tile"), tile => Assert.Equal("2", tile.GetAttribute("data-change-step")));
        Assert.All(freshPage.QuerySelectorAll(".market-map__tile"), tile => Assert.Contains("market-map__tile--picture-colour", tile.ClassName, StringComparison.Ordinal));
        Assert.Empty(freshPage.QuerySelectorAll(".market-map .choice-control, .market-map__change"));
    }

    /// <summary>The label of a tile without its methodology link.</summary>
    private static string Label(IElement term) => term.TextContent.Trim();

    private static string Text(IElement element) => element.TextContent.Trim();

    private static string? Address(IElement element) => element.GetAttribute("href");

    [Fact]
    public async Task AMarketValueOfZeroIsLeftOut()
    {
        using var host = new HubTestHost(HubSamples.Hub([], capitalisation: [new(new DateOnly(2026, 12, 19), 0m)]));

        var document = await host.GetAsync($"/{HubSamples.GameSlug}/");

        Assert.DoesNotContain("$0.00", document.Body!.TextContent, StringComparison.Ordinal);
    }
}
