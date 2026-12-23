using System.Net;
using AngleSharp.Html.Parser;
using MySqlConnector;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.TradingCardLists.List;

/// <summary>The lists across all sets and the worth of a set, against two invented sets of ten cards and a booster box.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class TradingCardListIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string ListPath = "/pokemon/prices/most-valuable-cards/";
    private const string GainersPath = "/pokemon/movers/gainers/";

    public Task InitializeAsync() => ExecuteAsync("""
        SET @game = (SELECT identifier FROM games WHERE slug = 'pokemon');
        UPDATE games SET is_released = 1 WHERE identifier = @game;
        INSERT INTO item_categories (identifier, game_identifier, path, slug, name, item_count, sort_order, created_at_utc)
            VALUES (900001, @game, 'first-set', 'first-set', 'First Set', 10, 1, UTC_TIMESTAMP()),
                (900002, @game, 'second-set', 'second-set', 'Second Set', 10, 2, UTC_TIMESTAMP()),
                (900003, @game, 'booster-boxes', 'booster-boxes', 'Booster Boxes', 1, 3, UTC_TIMESTAMP());
        INSERT INTO items (identifier, game_identifier, item_class_identifier, category_identifier, source_key, name, slug, status, attributes, updated_at_utc, created_at_utc)
            WITH RECURSIVE numbers AS (SELECT 1 AS number UNION ALL SELECT number + 1 FROM numbers WHERE number < 21)
            SELECT 900000 + number, @game, (SELECT MIN(identifier) FROM item_classes WHERE game_identifier = @game), 900001 + (number - 1) DIV 10, CONCAT('test-', number),
                IF(number = 21, 'First Set Booster Box', CONCAT('Card ', number)), CONCAT('card-', number), 'Active',
                IF(number = 21, '{"sealedKind":"Booster Boxes","productIdentifier":21,"setIdentifier":1,"setName":"First Set"}',
                    CONCAT('{"cardName":"Card ', number, '","number":"', number, '/20","setName":"A Set","rarity":"Rare","cardType":"Fire"}')),
                UTC_TIMESTAMP(), UTC_TIMESTAMP() FROM numbers;
        INSERT INTO item_variants (identifier, game_identifier, item_identifier, slug, label, sort_order, status, created_at_utc)
            SELECT identifier, @game, identifier, 'standard', 'Standard', 1, 'Active', UTC_TIMESTAMP() FROM items WHERE identifier > 900000;
        UPDATE items SET default_variant_identifier = identifier WHERE identifier > 900000;
        INSERT INTO reference_prices (variant_identifier, price, marketplace_count, total_quantity, listed_value, change_percent_30_days, price_changed_at_utc, calculated_at_utc)
            SELECT identifier, IF(identifier = 900021, 5000, identifier - 900000), 1, 0, 0, 4, UTC_TIMESTAMP(), UTC_TIMESTAMP() FROM items WHERE identifier > 900000;
        INSERT INTO page_index_states (created_at_utc, page_type, game_identifier, entity_identifier, url_path, state, passes_data_quality, release_priority, content_changed_at_utc)
            VALUES (UTC_TIMESTAMP(), 'ItemList', @game, 900001, '/pokemon/first-set/', 'Indexable', 1, 0, UTC_TIMESTAMP()),
                (UTC_TIMESTAMP(), 'Item', @game, 900021, '/pokemon/items/card-21/', 'Indexable', 1, 0, UTC_TIMESTAMP());
        """);

    public async Task DisposeAsync()
    {
        // The games are kept by the reset.
        await ExecuteAsync("UPDATE games SET is_released = 0 WHERE slug = 'pokemon'");
        await fixture.ResetAsync();
    }

    [Fact]
    public async Task TheListsAndTheSetPageShowTheCardsWithoutTheBox()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString, new Dictionary<string, string?>());
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(new Uri(ListPath, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, ListPath, "index, follow, max-image-preview:large", "public");
        var main = new HtmlParser().ParseDocument(html).QuerySelector("main")!;
        Assert.Equal(20, main.QuerySelectorAll(".trading-card-binder .trading-card").Length);
        Assert.Contains("Card 20", main.QuerySelector(".trading-card-binder .trading-card")!.TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("Booster Box", main.TextContent, StringComparison.Ordinal);
        Assert.Empty(main.QuerySelectorAll("[style]"));

        // The gainers have the address of every game. Eleven cards cost 10 dollars or more, and two sets make no list of the best card of each.
        var gainers = new HtmlParser().ParseDocument(await client.GetStringAsync(new Uri(GainersPath, UriKind.Relative)));
        Assert.Equal(11, gainers.QuerySelectorAll(".trading-card-binder .trading-card").Length);
        Assert.EndsWith(GainersPath, gainers.QuerySelector("link[rel=canonical]")!.GetAttribute("href"), StringComparison.Ordinal);
        foreach (var path in new[] { "/pokemon/prices/biggest-rises/", "/pokemon/prices/cards-under-20-dollars/", "/cs2/prices/most-valuable-cards/" })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(new Uri(path, UriKind.Relative))).StatusCode);
        }

        var hub = await client.GetStringAsync(new Uri("/pokemon/", UriKind.Relative));
        Assert.Contains($"href=\"{ListPath}\"", hub, StringComparison.Ordinal);
        Assert.Contains(GainersPath, hub, StringComparison.Ordinal);
        Assert.Single(new HtmlParser().ParseDocument(hub).QuerySelectorAll("#card-lists-heading"));
        var sitemap = await client.GetStringAsync(new Uri("/sitemaps/pages-1.xml", UriKind.Relative));
        Assert.Contains(ListPath, sitemap, StringComparison.Ordinal);
        Assert.Contains(GainersPath, sitemap, StringComparison.Ordinal);

        var worth = new HtmlParser().ParseDocument(await client.GetStringAsync(new Uri("/pokemon/first-set/", UriKind.Relative)))
            .QuerySelector("[aria-labelledby=set-worth-heading]")!;
        Assert.Contains("$55.00", worth.TextContent, StringComparison.Ordinal);
        Assert.Contains("$5,000.00", worth.TextContent, StringComparison.Ordinal);
        Assert.Equal("/pokemon/items/card-21/", Assert.Single(worth.QuerySelectorAll("a[href]")).GetAttribute("href"));
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString + ";AllowUserVariables=true");
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // The statements are constants of this test.
        command.CommandText = sql;
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }
}
