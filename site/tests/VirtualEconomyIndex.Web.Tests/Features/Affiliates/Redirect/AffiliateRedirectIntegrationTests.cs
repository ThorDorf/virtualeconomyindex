using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using MySqlConnector;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Web.Tests.Features.Affiliates.Redirect;

/// <summary>
/// <c>/go/{marketplace}/</c> in the one Web host against MySQL 8.4, migrated by the host: the stored row, the 404 cases, the headers and
/// the crawler skip. The marketplace <c>Shown</c> has an invented affiliate template; <c>Plain</c> has none.
/// </summary>
[Trait("Category", "Integration")]
public sealed class AffiliateRedirectIntegrationTests : IAsyncLifetime
{
    private const string Chrome = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

    private string databaseConnectionString = string.Empty;

    public async Task InitializeAsync() => databaseConnectionString = await TestMySqlServer.CreateDatabaseAsync("affiliate_redirect_integration_tests");

    public async Task DisposeAsync() => await TestMySqlServer.DropDatabaseAsync(databaseConnectionString);

    [Fact]
    public async Task Clicks_are_stored_without_a_user_identifier_and_unknown_targets_return_404()
    {
        using var host = new HostingWebApplicationFactory(databaseConnectionString, new Dictionary<string, string?>
        {
            ["Database:MigrateAtStart"] = "true",
            ["Marketplaces:Shown:AffiliateEnabled"] = "true",
            ["Marketplaces:Shown:AffiliateUrlTemplate"] = "{listingUrl}?reference=sample",
        });
        using var client = host.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });
        client.DefaultRequestHeaders.UserAgent.ParseAdd(Chrome);

        // Creating the client started the host, which applied the migrations.
        await SeedAsync();

        using (var request = new HttpRequestMessage(HttpMethod.Get, "/go/shown/?item=sample-item&variant=stattrak-field-tested&placement=ComparisonTable&url=https%3A%2F%2Fevil.example.test%2F"))
        {
            request.Headers.Referrer = new Uri("http://localhost/cs2/items/sample-item/");
            using var response = await client.SendAsync(request);

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal(new Uri("https://shown.example.test/item/5001?reference=sample"), response.Headers.Location);
            Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
            Assert.Equal("noindex, nofollow", string.Join(", ", response.Headers.GetValues("X-Robots-Tag")));
            Assert.False(response.Headers.Contains("Set-Cookie"));
        }

        using (var response = await client.GetAsync(new Uri("/go/plain/?placement=Newsletter", UriKind.Relative)))
        {
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal(new Uri("https://plain.example.test/"), response.Headers.Location);
        }

        foreach (var path in new[]
        {
            "/go/missing/",
            "/go/hidden/",
            "/go/shown/?item=missing-item",
            "/go/shown/?item=sample-item&variant=missing-variant",
            "/go/shown/?variant=stattrak-field-tested",
            "/go/shown/?item=dota2/sample-item",
        })
        {
            using var response = await client.GetAsync(new Uri(path, UriKind.Relative));
            Assert.True(HttpStatusCode.NotFound == response.StatusCode, $"{path} answered {response.StatusCode}.");
            Assert.False(response.Headers.Contains("Set-Cookie"));
        }

        using (var crawlerRequest = new HttpRequestMessage(HttpMethod.Get, "/go/plain/"))
        {
            crawlerRequest.Headers.UserAgent.Clear();
            crawlerRequest.Headers.UserAgent.ParseAdd("Mozilla/5.0 (compatible; bingbot/2.0; +http://www.bing.com/bingbot.htm)");
            using var response = await client.SendAsync(crawlerRequest);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        }

        // Two games have an item with this slug: the game in the link decides, and without one the site's first game.
        foreach (var (item, listing) in new[] { ("rust%2Ftwin-item", "5003"), ("cs2%2Ftwin-item", "5002"), ("twin-item", "5002") })
        {
            using var twinRequest = new HttpRequestMessage(HttpMethod.Get, $"/go/shown/?item={item}&variant=standard");
            twinRequest.Headers.UserAgent.Clear();
            twinRequest.Headers.UserAgent.ParseAdd("Mozilla/5.0 (compatible; bingbot/2.0; +http://www.bing.com/bingbot.htm)");
            using var response = await client.SendAsync(twinRequest);
            Assert.Equal(new Uri($"https://shown.example.test/item/{listing}?reference=sample"), response.Headers.Location);
        }

        var rows = await ReadClicksAsync();
        Assert.Equal(2, rows.Count);
        Assert.Equal((901, (int?)5001, "Item", "ComparisonTable", true, (string?)null, "Desktop"), rows[0].Columns);
        Assert.Equal((903, (int?)null, "Unknown", "Newsletter", false, (string?)null, "Desktop"), rows[1].Columns);
        Assert.All(rows, row => Assert.Matches("^[0-9a-f]{64}$", row.AddressHash));
        Assert.Equal(rows[0].AddressHash, rows[1].AddressHash);
        Assert.All(rows, row => Assert.InRange(row.ClickedAtUtc, DateTime.UtcNow.AddMinutes(-10), DateTime.UtcNow.AddMinutes(1)));
    }

    private const string SeedSql = """
            SET FOREIGN_KEY_CHECKS = 0;
            INSERT INTO marketplaces (identifier, created_at_utc, connector_name, slug, name, website_url, marketplace_type, quote_currency_identifier, is_enabled, is_displayed, includes_in_reference_price, allows_api_redistribution, permission_status, sort_order)
            VALUES (901, '2027-01-01 00:00:00', 'Shown', 'shown', 'Shown', 'https://shown.example.test/', 'PeerToPeer', 1, 1, 1, 0, 0, 'NotAsked', 1),
                   (902, '2027-01-01 00:00:00', 'Hidden', 'hidden', 'Hidden', 'https://hidden.example.test/', 'PeerToPeer', 1, 1, 0, 0, 0, 'NotAsked', 2),
                   (903, '2027-01-01 00:00:00', 'Plain', 'plain', 'Plain', 'https://plain.example.test/', 'PeerToPeer', 1, 1, 1, 0, 0, 'NotAsked', 3);
            INSERT INTO items (identifier, game_identifier, item_class_identifier, source_key, name, slug, status, updated_at_utc, created_at_utc)
            VALUES (6001, 1, 1, 'sample-item', 'Sample item', 'sample-item', 'Active', '2027-01-01 00:00:00', '2027-01-01 00:00:00'),
                   (6002, 1, 1, 'twin-item-one', 'Twin item', 'twin-item', 'Active', '2027-01-01 00:00:00', '2027-01-01 00:00:00'),
                   (6003, 30, 1, 'twin-item-two', 'Twin item', 'twin-item', 'Active', '2027-01-01 00:00:00', '2027-01-01 00:00:00');
            INSERT INTO item_variants (identifier, item_identifier, game_identifier, slug, label, sort_order, status, created_at_utc)
            VALUES (5001, 6001, 1, 'stattrak-field-tested', 'StatTrak Field-Tested', 1, 'Active', '2027-01-01 00:00:00'),
                   (5002, 6002, 1, 'standard', 'Standard', 1, 'Active', '2027-01-01 00:00:00'),
                   (5003, 6003, 30, 'standard', 'Standard', 1, 'Active', '2027-01-01 00:00:00');
            INSERT INTO marketplace_listing_summaries (variant_identifier, marketplace_identifier, lowest_price, listing_url, last_changed_at_utc, last_seen_at_utc)
            VALUES (5001, 901, 1.0000, 'https://shown.example.test/item/5001', '2027-01-01 00:00:00', '2027-01-01 00:00:00'),
                   (5002, 901, 1.0000, 'https://shown.example.test/item/5002', '2027-01-01 00:00:00', '2027-01-01 00:00:00'),
                   (5003, 901, 1.0000, 'https://shown.example.test/item/5003', '2027-01-01 00:00:00', '2027-01-01 00:00:00');
            SET FOREIGN_KEY_CHECKS = 1;
        """;

    private async Task SeedAsync()
    {
        await using var connection = new MySqlConnection(databaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = SeedSql;
        await command.ExecuteNonQueryAsync();
    }

    private async Task<List<StoredClick>> ReadClicksAsync()
    {
        await using var connection = new MySqlConnection(databaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT marketplace_identifier, variant_identifier, page_type, placement, is_affiliate_link, country_code, device_class, address_hash, clicked_at_utc
            FROM affiliate_clicks ORDER BY identifier
            """;
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<StoredClick>();
        while (await reader.ReadAsync())
        {
            rows.Add(new StoredClick(
                (
                    reader.GetInt32(0),
                    reader.IsDBNull(1) ? null : reader.GetInt32(1),
                    reader.GetString(2),
                    reader.GetString(3),
                    reader.GetBoolean(4),
                    reader.IsDBNull(5) ? null : reader.GetString(5),
                    reader.GetString(6)),
                reader.GetString(7),
                reader.GetDateTime(8)));
        }

        return rows;
    }

    private sealed record StoredClick(
        (int Marketplace, int? Variant, string PageType, string Placement, bool IsAffiliateLink, string? CountryCode, string DeviceClass) Columns,
        string AddressHash,
        DateTime ClickedAtUtc);
}
