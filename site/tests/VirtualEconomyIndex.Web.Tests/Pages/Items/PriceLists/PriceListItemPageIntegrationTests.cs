using System.Globalization;
using AngleSharp.Html.Parser;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MySqlConnector;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.PriceLists;

/// <summary>The item page of a game without pictures and with one exchange: the price carries it, and it leads on to the price lists.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class PriceListItemPageIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        await AddItemAsync(900001, "Dragon bones", "dragon-bones", 1474, 3954);
        await AddItemAsync(900002, "Big bones", "big-bones", 299, 308);
        await AddItemAsync(900003, "Hydra bones", "hydra-bones", 7050, 7744);
        await AddItemAsync(900004, "Maple longbow", "maple-longbow", 3000, 3000);
        await AddItemAsync(900005, "Rune scimitar", "rune-scimitar", 5000, 5000);
        await AddItemAsync(900006, "Bronze dagger", "bronze-dagger", 12, 12);
        await ExecuteAsync("UPDATE games SET is_released = 1 WHERE slug = 'osrs'");
    }

    public async Task DisposeAsync()
    {
        // The games are kept by the reset.
        await ExecuteAsync("UPDATE games SET is_released = 0 WHERE slug = 'osrs'");
        await fixture.ResetAsync();
    }

    [Fact]
    public async Task The_hub_of_the_game_leads_to_every_list()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString, new Dictionary<string, string?>());
        using var client = factory.CreateClient();

        var document = new HtmlParser().ParseDocument(await client.GetStringAsync(new Uri("/osrs/", UriKind.Relative)));

        var listCount = factory.Services.GetRequiredService<IOptions<ItemPriceListOptions>>().Value.Games["osrs"].Lists.Count;
        Assert.Equal(listCount, document.QuerySelectorAll("main a[href^='/osrs/prices/']").Select(link => link.GetAttribute("href")).Distinct().Count());
        Assert.DoesNotContain("$", document.QuerySelector("main")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_page_shows_gold_on_the_colour_of_the_game_and_leads_to_the_list_of_the_item()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString, new Dictionary<string, string?>());
        using var client = factory.CreateClient();

        var document = new HtmlParser().ParseDocument(await client.GetStringAsync(new Uri("/osrs/items/dragon-bones/", UriKind.Relative)));
        var main = document.QuerySelector("main")!;

        var stage = main.QuerySelector(".item-stage")!;
        Assert.Equal("3", stage.GetAttribute("data-item-tint"));
        Assert.Contains("3,954 gp", stage.TextContent, StringComparison.Ordinal);
        Assert.Equal("/osrs/prices/prayer-training/", stage.QuerySelector(".item-stage__button")!.GetAttribute("href"));
        Assert.Equal(" gp", stage.QuerySelector(".stage-graph")!.GetAttribute("data-suffix"));
        Assert.Equal(["/osrs/items/big-bones/", "/osrs/items/hydra-bones/"], main.QuerySelectorAll(".item-graph-tile").Select(tile => tile.GetAttribute("href")!).Order(StringComparer.Ordinal));
        Assert.Equal(8, main.QuerySelectorAll("a[href^='/osrs/prices/']").Select(link => link.GetAttribute("href")).Distinct().Count());

        // Similar is from half to double, and an item with a tile above is not offered again.
        Assert.Equal(
            ["/osrs/items/maple-longbow/", "/osrs/items/rune-scimitar/"],
            main.QuerySelectorAll(".item-card a[href^='/osrs/items/']").Select(link => link.GetAttribute("href")!).Order(StringComparer.Ordinal));

        // The stored quantity is 1 because the exchange tells none; no listings are claimed. One number alone is no price range.
        Assert.DoesNotContain(main.QuerySelectorAll("h2"), heading => heading.TextContent == "Price range");
        Assert.DoesNotContain("Listings", main.TextContent, StringComparison.Ordinal);
        Assert.Contains("Grand Exchange price", stage.QuerySelector(".item-stage__note")!.TextContent, StringComparison.Ordinal);
        Assert.Equal("RuneScape Wiki", stage.QuerySelector(".item-stage__note a[href^='https://oldschool.runescape.wiki/']")!.TextContent);
        Assert.Equal("Dragon bones GE Price and Chart (OSRS)", document.Title);
        Assert.Contains("Dragon bones costs 3,954 gp", document.QuerySelector("meta[name=description]")!.GetAttribute("content")!, StringComparison.Ordinal);
        Assert.Contains("Jagex", document.QuerySelector(".footer__disclaimer")!.TextContent, StringComparison.Ordinal);
        Assert.Null(main.QuerySelector("img"));
        Assert.Null(main.QuerySelector("#item-marketplaces-heading"));
        Assert.DoesNotContain("$", main.TextContent, StringComparison.Ordinal);
        Assert.Empty(main.QuerySelectorAll("[style]"));
    }

    [Fact]
    public async Task The_hub_leads_to_the_price_lists_and_speaks_of_items()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString, new Dictionary<string, string?>());
        using var client = factory.CreateClient();

        var document = new HtmlParser().ParseDocument(await client.GetStringAsync(new Uri("/osrs/", UriKind.Relative)));

        // Without trades there is no exchange board, so the most traded items have a card as well.
        var cards = document.QuerySelectorAll(".price-list-card").Select(link => link.GetAttribute("href")!).ToList();
        Assert.Equal(
            ["/osrs/prices/prayer-training/", "/osrs/prices/herblore-training/", "/osrs/prices/construction-training/", "/osrs/prices/crafting-training/", "/osrs/prices/most-traded/"],
            cards.Take(5));
        Assert.Equal(8, cards.Count);
        Assert.Null(document.QuerySelector("main a[href='/osrs/cases/'], main a[href='/osrs/collections/']"));
        Assert.Equal("Old School RuneScape Grand Exchange prices", document.QuerySelector("h1")!.TextContent);
        Assert.DoesNotContain("skin", document.Title + document.QuerySelector("meta[name=description]")!.GetAttribute("content") + document.QuerySelector("main")!.TextContent, StringComparison.OrdinalIgnoreCase);
    }

    private Task AddItemAsync(int identifier, string name, string slug, int yearAgo, int price) => ExecuteAsync(string.Create(CultureInfo.InvariantCulture, $"""
        INSERT INTO items (identifier, game_identifier, item_class_identifier, source_key, name, slug, status, updated_at_utc, created_at_utc)
            VALUES ({identifier}, 20, 60, '{identifier}', '{name}', '{slug}', 'Active', UTC_TIMESTAMP(), UTC_TIMESTAMP());
        INSERT INTO item_variants (identifier, game_identifier, item_identifier, slug, label, sort_order, status, created_at_utc)
            VALUES ({identifier}, 20, {identifier}, 'standard', 'Standard', 1, 'Active', UTC_TIMESTAMP());
        UPDATE items SET default_variant_identifier = {identifier} WHERE identifier = {identifier};
        INSERT INTO reference_price_daily (variant_identifier, price_date, close_price, marketplace_count, total_quantity, listed_value, history_basis)
            VALUES ({identifier}, DATE_SUB(DATE(UTC_TIMESTAMP()), INTERVAL 366 DAY), {yearAgo}, 1, 0, 0, 'Backcast'),
                ({identifier}, DATE_SUB(DATE(UTC_TIMESTAMP()), INTERVAL 2 DAY), {price}, 1, 0, 0, 'Backcast'),
                ({identifier}, DATE_SUB(DATE(UTC_TIMESTAMP()), INTERVAL 1 DAY), {price}, 1, 0, 0, 'Archive');
        INSERT INTO reference_prices (variant_identifier, price, lowest_price, lowest_marketplace_identifier, marketplace_count, total_quantity, listed_value, price_changed_at_utc, calculated_at_utc)
            SELECT {identifier}, {price}, {price}, MIN(identifier), 1, 1, {price}, UTC_TIMESTAMP(), UTC_TIMESTAMP() FROM marketplaces;
        INSERT INTO marketplace_listing_summaries (variant_identifier, marketplace_identifier, lowest_price, last_changed_at_utc, last_seen_at_utc)
            SELECT {identifier}, MIN(identifier), {price}, UTC_TIMESTAMP(), UTC_TIMESTAMP() FROM marketplaces;
        INSERT INTO page_index_states (identifier, created_at_utc, page_type, game_identifier, entity_identifier, url_path, state, passes_data_quality, release_priority, content_changed_at_utc)
            VALUES ({identifier}, UTC_TIMESTAMP(), 'Item', 20, {identifier}, '/osrs/items/{slug}/', 'Indexable', 1, 0, UTC_TIMESTAMP());
        """));

    private async Task ExecuteAsync(string statements)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
#pragma warning disable CA2100 // Only constants of this test.
        await using var command = new MySqlCommand(statements, connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }
}
