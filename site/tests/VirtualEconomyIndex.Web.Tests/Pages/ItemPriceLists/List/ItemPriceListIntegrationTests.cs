using System.Net;
using System.Text.Encodings.Web;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.ItemPriceLists.List;

/// <summary>The price lists of a game before and after its release, against one item with a year of prices.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ItemPriceListIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string PrayerPath = "/osrs/prices/prayer-training/";

    public Task InitializeAsync() => ExecuteAsync("""
        INSERT INTO items (identifier, game_identifier, item_class_identifier, source_key, name, slug, status, updated_at_utc, created_at_utc)
            SELECT 900001, identifier, 60, '536', 'Dragon bones', 'dragon-bones', 'Active', UTC_TIMESTAMP(), UTC_TIMESTAMP() FROM games WHERE slug = 'osrs';
        INSERT INTO item_variants (identifier, game_identifier, item_identifier, slug, label, sort_order, status, created_at_utc)
            SELECT 900001, identifier, 900001, 'standard', 'Standard', 1, 'Active', UTC_TIMESTAMP() FROM games WHERE slug = 'osrs';
        INSERT INTO items (identifier, game_identifier, item_class_identifier, source_key, name, slug, status, updated_at_utc, created_at_utc)
            SELECT 900002, identifier, 62, '1038', 'Red partyhat', 'red-partyhat', 'Active', UTC_TIMESTAMP(), UTC_TIMESTAMP() FROM games WHERE slug = 'rs3';
        INSERT INTO item_variants (identifier, game_identifier, item_identifier, slug, label, sort_order, status, created_at_utc)
            SELECT 900002, identifier, 900002, 'standard', 'Standard', 1, 'Active', UTC_TIMESTAMP() FROM games WHERE slug = 'rs3';
        UPDATE items SET default_variant_identifier = identifier WHERE identifier IN (900001, 900002);
        INSERT INTO reference_price_daily (variant_identifier, price_date, close_price, marketplace_count, total_quantity, listed_value)
            VALUES (900002, DATE_SUB(DATE(UTC_TIMESTAMP()), INTERVAL 366 DAY), 40000000000, 1, 0, 0), (900002, DATE_SUB(DATE(UTC_TIMESTAMP()), INTERVAL 1 DAY), 50000000000, 1, 0, 0),
                (900001, DATE_SUB(DATE(UTC_TIMESTAMP()), INTERVAL 366 DAY), 1474, 1, 0, 0), (900001, DATE_SUB(DATE(UTC_TIMESTAMP()), INTERVAL 1 DAY), 3954, 1, 0, 0);
        """);

    public async Task DisposeAsync()
    {
        // The games are kept by the reset.
        await ExecuteAsync("UPDATE games SET is_released = 0 WHERE slug IN ('osrs', 'rs3')");
        await fixture.ResetAsync();
    }

    [Fact]
    public async Task The_lists_do_not_exist_before_the_release_of_the_game()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync(PrayerPath)).Status);
    }

    [Fact]
    public async Task A_released_game_shows_its_list_in_game_gold_and_without_inline_styles()
    {
        await ExecuteAsync("UPDATE games SET is_released = 1 WHERE slug = 'osrs'");
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString, new Dictionary<string, string?> { ["ItemPriceLists:MinimumPricedItemsPercent"] = "0" });
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(new Uri(PrayerPath, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, PrayerPath, "index, follow, max-image-preview:large", "public");
        var main = new HtmlParser().ParseDocument(html).QuerySelector("main")!;

        // The comparison of the methods comes first: 51,724 and 25,862 bones of 3,954.
        var methods = main.QuerySelector("tbody tr")!.TextContent;
        Assert.Contains("204.5M", methods, StringComparison.Ordinal);
        Assert.Contains("102.3M", methods, StringComparison.Ordinal);
        var row = main.QuerySelectorAll("tbody")[^1].QuerySelector("tr")!.TextContent;
        Assert.Contains("Dragon bones", row, StringComparison.Ordinal);
        Assert.Contains("15.7 gp", row, StringComparison.Ordinal);
        Assert.Contains("+168%", row, StringComparison.Ordinal);
        Assert.DoesNotContain("$", main.TextContent, StringComparison.Ordinal);
        Assert.Null(main.QuerySelector("img"));
        Assert.Empty(main.QuerySelectorAll("[style]"));
        Assert.Contains(PrayerPath, await client.GetStringAsync(new Uri("/sitemaps/pages-1.xml", UriKind.Relative)), StringComparison.Ordinal);

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(new Uri("/osrs/prices/no-such-list/", UriKind.Relative))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(new Uri("/cs2/prices/runes/", UriKind.Relative))).StatusCode);
    }

    [Fact]
    public async Task The_page_of_the_game_opens_with_the_board_and_a_list_without_company_gets_no_card()
    {
        await ExecuteAsync("UPDATE games SET is_released = 1 WHERE slug = 'osrs'");
        await ExecuteAsync("""
            INSERT INTO source_price_daily (variant_identifier, source_name, price_date, price_kind, price_amount, currency_code, volume, imported_at_utc)
                WITH RECURSIVE days AS (SELECT 1 AS day UNION ALL SELECT day + 1 FROM days WHERE day < 30)
                SELECT 900001, 'RuneScapeWiki', DATE_SUB(DATE(UTC_TIMESTAMP()), INTERVAL day DAY), 'AverageSale', 4000, 'XXX', 1000, UTC_TIMESTAMP() FROM days;
            """);

        var (status, html) = await GetAsync("/osrs/");

        Assert.Equal(HttpStatusCode.OK, status);
        var main = new HtmlParser().ParseDocument(html).QuerySelector("main")!;
        var board = main.QuerySelector(".exchange-board")!;
        Assert.Contains("4.0M gp changes hands every day", board.QuerySelector("h1")!.TextContent, StringComparison.Ordinal);
        Assert.NotNull(board.QuerySelector(".exchange-board__note time"));
        Assert.Contains("3,954", Assert.Single(board.QuerySelectorAll("tbody tr")).TextContent, StringComparison.Ordinal);

        // Only one item of the prayer list has a price here, below MinimumPricedItemsPercent, so the page does not lead to the list yet.
        Assert.Empty(main.QuerySelectorAll(".price-list-card"));
        Assert.Null(main.QuerySelector($"a[href='{PrayerPath}']"));
        Assert.Empty(main.QuerySelectorAll("[style]"));
    }

    [Fact]
    public async Task A_second_game_has_its_own_lists_texts_and_source()
    {
        await ExecuteAsync("UPDATE games SET is_released = 1 WHERE slug = 'rs3'");

        var (status, html) = await GetAsync("/rs3/prices/rares/");

        Assert.Equal(HttpStatusCode.OK, status);
        var main = new HtmlParser().ParseDocument(html).QuerySelector("main")!;
        Assert.Contains("50.0B gp", main.QuerySelector("tbody tr")!.TextContent, StringComparison.Ordinal);
        Assert.NotNull(main.QuerySelector("a[href='https://runescape.wiki/w/RuneScape:Real-time_Prices']"));
        Assert.DoesNotContain("Old School", main.TextContent, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync("/rs3/prices/raid-gear/")).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync("/osrs/prices/rares/")).Status);
    }

    [Fact]
    public async Task A_text_can_quote_the_methods_of_a_list()
    {
        await ExecuteAsync("UPDATE games SET is_released = 1 WHERE slug = 'osrs'");
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString, new Dictionary<string, string?> { ["ItemPriceLists:MinimumPricedItemsPercent"] = "0" });
        await using var scope = factory.Services.CreateAsyncScope();
        var context = new ShortCodeContext("/learn/example/", "osrs");

        var costs = await BuildTableAsync("training-costs", "prayer-training", "2");
        var skills = await BuildTableAsync("skill-costs");

        Assert.Equal(["Chaos altar", "Gilded altar"], costs!.Rows.Select(row => Text(row.Cells["Method"])));
        Assert.Contains("102.3M", Text(costs.Rows[0].Cells["CostOfHighestLevel"]), StringComparison.Ordinal);
        Assert.Contains($"href=\"{PrayerPath}\"", Text(Assert.Single(skills!.Rows).Cells["Skill"]), StringComparison.Ordinal);
        Assert.Null(await BuildTableAsync("training-costs", "no-such-list", "2"));
        Assert.Equal("Chaos altar", await ResolveAsync("prayer-training", "method", "lowest"));
        Assert.Contains("204.5M", await ResolveAsync("prayer-training", "cost", "highest"), StringComparison.Ordinal);
        Assert.Null(await ResolveAsync("prayer-training", "cost", "middle"));
        Assert.Null(await ResolveAsync("no-such-list", "cost", "lowest"));

        async Task<TableBlockViewModel?> BuildTableAsync(string key, params string[] arguments) =>
            await scope.ServiceProvider.GetServices<ITableShortCodeSource>().Single(source => source.Key == key).BuildAsync(arguments, context, CancellationToken.None);

        async Task<string?> ResolveAsync(params string[] arguments)
        {
            var invocation = new ShortCodeInvocation("training", arguments, IsBlock: false);
            var resolver = scope.ServiceProvider.GetServices<IShortCodeResolver>().Single(candidate => candidate.CanResolve(invocation));
            return await resolver.ResolveAsync(invocation, context, CancellationToken.None) is InlineShortCodeResult result ? Text(result.Html) : null;
        }
    }

    private static string Text(IHtmlContent html)
    {
        using var writer = new StringWriter();
        html.WriteTo(writer, HtmlEncoder.Default);
        return writer.ToString();
    }

    private async Task<(HttpStatusCode Status, string Html)> GetAsync(string path)
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString, new Dictionary<string, string?> { ["ItemPriceLists:MinimumPricedItemsPercent"] = "0" });
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    private async Task ExecuteAsync(string statement)
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
#pragma warning disable CA2100 // Only constants of this test.
        await using var command = new MySqlCommand(statement, connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }
}
