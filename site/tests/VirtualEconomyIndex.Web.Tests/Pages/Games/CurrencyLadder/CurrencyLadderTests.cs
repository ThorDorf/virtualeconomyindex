using AngleSharp.Dom;
using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.PathOfExile;
using VirtualEconomyIndex.Web.Pages.Games.CurrencyLadder;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Tests.Pages.Games.Hub;

namespace VirtualEconomyIndex.Web.Tests.Pages.Games.CurrencyLadder;

/// <summary>The currency ladder on the game hub, rendered by the real Web host with fake read models.</summary>
public sealed class CurrencyLadderTests
{
    private const string Path = "/sample-game/";

    private static readonly Dictionary<string, string?> Settings = new()
    {
        ["CurrencyLadder:MinimumRungCount"] = "4",
        ["CurrencyLadder:Games:sample-game:Unit"] = "Chaos Orb",
        ["CurrencyLadder:Games:sample-game:ComparedWith"] = "Divine Orb",
        ["CurrencyLadder:Games:sample-game:Plurals:Mirror of Kalandra"] = "Mirrors of Kalandra",
        ["CurrencyLadder:Games:sample-game:Plurals:Divine Orb"] = "Divine Orbs",
        ["CurrencyLadder:Games:sample-game:Plurals:Scroll of Wisdom"] = "Scrolls of Wisdom",
        ["GameHub:GamesWithTopItems:0"] = "sample-game",
    };

    private static readonly MarketMapItemReadModel[] Items =
    [
        Item("Divine Orb", 230m),
        Item("Scroll of Wisdom", 0.04m),
        Item("Mirror of Kalandra", 299_000m),
        Item("Not On The Ladder", 5m),
    ];

    [Fact]
    public async Task The_currencies_stand_from_the_most_to_the_least_valuable_and_two_are_compared()
    {
        using var host = new HubTestHost(HubSamples.Hub(), settings: Settings, marketItems: Items);

        var ladder = (await host.GetAsync(Path)).QuerySelector(".currency-ladder")!;

        Assert.Equal("1 Mirror of Kalandra is worth 1,300 Divine Orbs", Text(ladder.QuerySelector(".currency-ladder__sentence")!));
        Assert.Equal(["Mirror of Kalandra", "Divine Orb", "Chaos Orb", "Scroll of Wisdom"], ladder.QuerySelectorAll("li").Select(rung => rung.GetAttribute("data-name")));
        Assert.Equal(["true", "true", "false", "false"], ladder.QuerySelectorAll("li").Select(rung => rung.GetAttribute("data-chosen")));
        Assert.Equal(["false", "true", "false", "false"], ladder.QuerySelectorAll("li").Select(rung => rung.GetAttribute("data-between")));

        // Without the script every rung but the currency of the prices is a link, and the buttons are hidden.
        Assert.Equal(["/sample-game/items/mirror-of-kalandra/", "/sample-game/items/divine-orb/", "/sample-game/items/scroll-of-wisdom/"], ladder.QuerySelectorAll("li a").Select(link => link.GetAttribute("href")));
        Assert.All(ladder.QuerySelectorAll("button"), button => Assert.True(button.HasAttribute("hidden")));
    }

    [Fact]
    public async Task Too_few_prices_or_a_game_without_a_ladder_show_none()
    {
        using var fewPrices = new HubTestHost(HubSamples.Hub(), settings: Settings, marketItems: Items[..2]);
        using var otherGame = new HubTestHost(HubSamples.Hub(), marketItems: Items);

        Assert.Null((await fewPrices.GetAsync(Path)).QuerySelector(".currency-ladder"));
        Assert.Null((await otherGame.GetAsync(Path)).QuerySelector(".currency-ladder"));
    }

    [Fact]
    public async Task A_category_card_names_its_most_expensive_item()
    {
        using var host = new HubTestHost(HubSamples.Hub(indexes: [], capitalisation: []), settings: Settings, marketItems: Items);

        var document = await host.GetAsync(Path);

        Assert.StartsWith("Mirror of Kalandra, ", Text(document.QuerySelector(".item-card:has(a[href='/sample-game/knives/']) .item-card__top-item")!), StringComparison.Ordinal);
        Assert.Null(document.QuerySelector(".item-card:has(a[href='/sample-game/rifles/']) .item-card__top-item"));
    }

    [Theory]
    [InlineData(1, 1, 0)]
    [InlineData(10, 1, 6)]
    [InlineData(1_000_000, 1, CurrencyLadderSection.MaximumGap)]
    public void The_gap_is_logarithmic(int upper, int lower, int expected) => Assert.Equal(expected, CurrencyLadderSection.GapBetween(upper, lower));

    [Theory]
    [InlineData("1306.4", "1,306")]
    [InlineData("12.34", "12.3")]
    [InlineData("1.504", "1.5")]
    [InlineData("1.001", "1")]
    public void An_amount_has_no_more_figures_than_a_comparison_needs(string amount, string expected) =>
        Assert.Equal(expected, CurrencyLadderSection.FormatAmount(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)));

    [Theory]
    [InlineData("PathOfExile", "poe")]
    [InlineData("PathOfExile2", "poe2")]
    public void The_shipped_ladder_names_listed_items_and_the_season_starts_with_the_league(string connector, string gameSlug)
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Shipped($"Web.Game.{connector}.json"))
            .AddJsonFile(Shipped($"Ingestion.{connector}.json"))
            .AddJsonFile(Shipped($"Ingestion.Game.{connector}.json"))
            .Build();

        var ladder = configuration.GetSection(CurrencyLadderOptions.SectionName).Get<CurrencyLadderOptions>()!.Games[gameSlug];
        var listed = configuration.GetSection($"CatalogueImport:{connector}:Items").GetChildren().Select(item => item["Name"]).ToHashSet();
        Assert.Contains(ladder.ComparedWith, ladder.Plurals.Keys);
        Assert.All(ladder.Plurals.Keys.Where(name => name != ladder.Unit), name => Assert.Contains(name, listed));

        // A new league changes both dates.
        Assert.Equal(
            configuration.GetSection($"Connectors:{connector}").Get<PathOfExileOptions>()!.LeagueStartsOn,
            configuration.GetSection("ItemPage").Get<ItemPageOptions>()!.SeasonStarts[gameSlug]);
    }

    private static string Shipped(string fileName) => System.IO.Path.Combine(AppContext.BaseDirectory, "Configuration", fileName);

    private static string Text(IElement element) => string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static MarketMapItemReadModel Item(string name, decimal price)
    {
        var slug = name.ToLowerInvariant().Replace(' ', '-');
        return new MarketMapItemReadModel(
            name, $"/sample-game/items/{slug}/", null, null, "Knives", null,
            new PriceReadModel(price, "USD", null, null, new DateTime(2026, 12, 20, 14, 0, 0, DateTimeKind.Utc)),
            1m, null, null, null, null, "knives");
    }
}
