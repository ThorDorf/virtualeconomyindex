using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Web.Features.Affiliates.Destinations;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Web.Tests.Features.Affiliates.Destinations;

/// <summary>The store against MySQL 8.4: only displayed marketplaces are found and the listing URL is that of the variant.</summary>
[Trait("Category", "Integration")]
public sealed class AffiliateMarketplaceStoreIntegrationTests : IAsyncLifetime
{
    private string databaseConnectionString = string.Empty;

    public async Task InitializeAsync() => databaseConnectionString = await TestMySqlServer.CreateDatabaseAsync("affiliate_marketplace_store_integration_");

    public async Task DisposeAsync() => await TestMySqlServer.DropDatabaseAsync(databaseConnectionString);

    [Fact]
    public async Task Finds_displayed_marketplaces_and_the_listing_url_of_the_variant()
    {
        await using var context = CreateContext();
        await context.Database.MigrateAsync();
        await SeedAsync();
        var store = new AffiliateMarketplaceStore(context);

        var withVariant = await store.FindAsync("shown", 5001, CancellationToken.None);
        var otherVariant = await store.FindAsync("shown", 5002, CancellationToken.None);
        var withoutVariant = await store.FindAsync("shown", null, CancellationToken.None);

        Assert.Equal("https://shown.example.test/item/5001", withVariant?.ListingUrl);
        Assert.Equal("AK-47 | Redline (Field-Tested)", withVariant?.MarketHashName);
        Assert.Equal("cs2", withVariant?.GameSlug);
        Assert.Null(otherVariant?.MarketHashName);
        Assert.Equal("Shown", withVariant?.ConnectorName);
        Assert.Equal((short)901, withVariant?.MarketplaceIdentifier);
        Assert.Null(otherVariant?.ListingUrl);
        Assert.NotNull(otherVariant);
        Assert.Null(withoutVariant?.ListingUrl);
        Assert.Null(await store.FindAsync("hidden", null, CancellationToken.None));
        Assert.Null(await store.FindAsync("missing", null, CancellationToken.None));
    }

    private VirtualEconomyIndexDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<VirtualEconomyIndexDbContext>().UseMySQL(databaseConnectionString).Options;
        return new VirtualEconomyIndexDbContext(options);
    }

    private const string SeedSql = """
            SET FOREIGN_KEY_CHECKS = 0;
            INSERT INTO marketplaces (identifier, created_at_utc, connector_name, slug, name, website_url, marketplace_type, quote_currency_identifier, is_enabled, is_displayed, includes_in_reference_price, allows_api_redistribution, permission_status, sort_order)
            VALUES (901, '2027-01-01 00:00:00', 'Shown', 'shown', 'Shown', 'https://shown.example.test/', 'PeerToPeer', 1, 1, 1, 0, 0, 'NotAsked', 1),
                   (902, '2027-01-01 00:00:00', 'Hidden', 'hidden', 'Hidden', 'https://hidden.example.test/', 'PeerToPeer', 1, 1, 0, 0, 0, 'NotAsked', 2);
            INSERT INTO marketplace_listing_summaries (variant_identifier, marketplace_identifier, lowest_price, listing_url, last_changed_at_utc, last_seen_at_utc)
            VALUES (5001, 901, 1.0000, 'https://shown.example.test/item/5001', '2027-01-01 00:00:00', '2027-01-01 00:00:00');
            INSERT INTO item_variants (identifier, item_identifier, game_identifier, market_hash_name, slug, label, sort_order, status, created_at_utc)
            VALUES (5001, 1, 1, 'AK-47 | Redline (Field-Tested)', 'field-tested', 'Field-Tested', 1, 'Active', '2027-01-01 00:00:00'),
                   (5002, 1, 1, 'AK-47 | Redline (Well-Worn)', 'well-worn', 'Well-Worn', 2, 'Active', '2027-01-01 00:00:00');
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
}
