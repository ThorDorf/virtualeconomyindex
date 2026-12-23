using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Marketplaces;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MarketplaceListQueryTests
{
    private readonly DatabaseFixture fixture;

    public MarketplaceListQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task QueryResolvesAfterRegistration()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IMarketplaceListQuery>());
    }

    [Fact]
    public async Task ListsFourMarketplacesOrderedByNameWithFees()
    {
        var list = await GetAsync();

        Assert.Equal(4, list.Marketplaces.Count);
        Assert.Equal(
            list.Marketplaces.Select(entry => entry.Name).OrderBy(name => name, StringComparer.Ordinal).ToArray(),
            list.Marketplaces.Select(entry => entry.Name).ToArray());

        var waxpeer = Assert.Single(list.Marketplaces, entry => entry.Slug == "waxpeer");
        Assert.Equal(2m, waxpeer.Fees.Schedule.BuyerFeePercent);
        Assert.Equal(6m, waxpeer.Fees.Schedule.SellerFeePercent);
        Assert.True(waxpeer.Fees.IsConfirmed);
        Assert.Equal(waxpeer.ConnectorName, waxpeer.Fees.ConnectorName);
        Assert.True(waxpeer.ItemCoverage > 0);
        Assert.NotNull(waxpeer.LastSeenAtUtc);
        Assert.Equal(DateTimeKind.Utc, waxpeer.LastSeenAtUtc.Value.Kind);
    }

    [Fact]
    public async Task CheapestSharesSumToOne()
    {
        var list = await GetAsync();

        Assert.Equal(1m, list.Marketplaces.Sum(entry => entry.CheapestShare), 4);
        Assert.Equal(
            list.Marketplaces.Sum(entry => entry.CheapestCount),
            await ScalarAsync("SELECT COUNT(*) FROM reference_prices WHERE price IS NOT NULL AND lowest_marketplace_identifier IS NOT NULL"));
        Assert.All(list.Marketplaces, entry => Assert.InRange(entry.CheapestShare, 0m, 1m));
    }

    [Fact]
    public async Task ItemsOfAnotherGameAreNotCounted()
    {
        const string pricedItem = "(SELECT identifier FROM (SELECT MIN(variant.item_identifier) AS identifier FROM reference_prices AS price JOIN item_variants AS variant ON variant.identifier = price.variant_identifier WHERE price.lowest_marketplace_identifier IS NOT NULL) AS first)";
        var before = await GetAsync();

        // A variant carries the game of its item, so both rows move.
        await ExecuteAsync($"UPDATE items AS item JOIN item_variants AS moved ON moved.item_identifier = item.identifier JOIN (SELECT identifier FROM games WHERE slug = 'osrs') AS game SET item.game_identifier = game.identifier, moved.game_identifier = game.identifier WHERE item.identifier = {pricedItem}");

        try
        {
            var after = await GetAsync();

            Assert.True(after.Marketplaces.Sum(entry => entry.ItemCoverage) < before.Marketplaces.Sum(entry => entry.ItemCoverage));
            Assert.True(after.Marketplaces.Sum(entry => entry.CheapestCount) < before.Marketplaces.Sum(entry => entry.CheapestCount));
            Assert.Equal(1m, after.Marketplaces.Sum(entry => entry.CheapestShare), 3);
        }
        finally
        {
            await fixture.ResetAsync();
        }
    }

    [Fact]
    public async Task UndisplayedMarketplaceIsAbsent()
    {
        await ExecuteAsync("UPDATE marketplaces SET is_displayed = 0 WHERE slug = 'bitskins'");

        try
        {
            var list = await GetAsync();

            Assert.Equal(3, list.Marketplaces.Count);
            Assert.DoesNotContain(list.Marketplaces, entry => entry.Slug == "bitskins");
        }
        finally
        {
            await ExecuteAsync("UPDATE marketplaces SET is_displayed = 1 WHERE slug = 'bitskins'");
        }
    }

    [Fact]
    public async Task CoverageIgnoresSummariesOlderThanTheStaleLimit()
    {
        var before = (await GetAsync()).Marketplaces.Single(entry => entry.Slug == "skinport").ItemCoverage;
        var cutoff = DatabaseFixture.SampleNowUtc.AddHours(-7);
        await ExecuteAsync(
            "UPDATE marketplace_listing_summaries SET last_seen_at_utc = @lastSeenAtUtc WHERE marketplace_identifier = (SELECT identifier FROM marketplaces WHERE slug = 'skinport') AND variant_identifier = (SELECT MIN(variant_identifier) FROM (SELECT variant_identifier FROM marketplace_listing_summaries WHERE marketplace_identifier = (SELECT identifier FROM marketplaces WHERE slug = 'skinport')) AS inner_summaries)",
            new MySqlParameter("@lastSeenAtUtc", cutoff));

        try
        {
            var after = (await GetAsync()).Marketplaces.Single(entry => entry.Slug == "skinport").ItemCoverage;

            Assert.Equal(before - 1, after);
        }
        finally
        {
            await fixture.ResetAsync();
        }
    }

    [Fact]
    public async Task ItemsOfAnotherGameDoNotCount()
    {
        var before = (await GetAsync()).Marketplaces.Single(entry => entry.Slug == "skinport");
        await ExecuteAsync(
            "UPDATE item_variants SET game_identifier = 30 WHERE identifier = (SELECT MIN(variant_identifier) FROM marketplace_listing_summaries WHERE marketplace_identifier = (SELECT identifier FROM marketplaces WHERE slug = 'skinport'))");

        try
        {
            var list = await GetAsync();

            Assert.Equal(before.ItemCoverage - 1, list.Marketplaces.Single(entry => entry.Slug == "skinport").ItemCoverage);
            Assert.Equal(1m, list.Marketplaces.Sum(entry => entry.CheapestShare), 4);
        }
        finally
        {
            await fixture.ResetAsync();
        }
    }

    [Fact]
    public async Task UncachedReadRunsAtMostThreeStatementsAndCachedReadNone()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IMarketplaceListQuery>();

        fixture.StatementCounter.Reset();
        var first = await query.GetAsync(CancellationToken.None);
        var uncachedCount = fixture.StatementCounter.Count;

        fixture.StatementCounter.Reset();
        var second = await query.GetAsync(CancellationToken.None);

        Assert.True(uncachedCount <= 3, $"The query ran {uncachedCount} statements.");
        Assert.Equal(first.Marketplaces.Select(entry => entry.Slug), second.Marketplaces.Select(entry => entry.Slug));
        Assert.Equal(0, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task CoveragePlanUsesTheMarketplaceLastSeenIndex()
    {
        await using var context = fixture.CreateContext();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT COUNT(*) FROM marketplace_listing_summaries WHERE marketplace_identifier = 1 AND last_seen_at_utc >= '2027-01-01 06:00:00'",
            "marketplace_listing_summaries",
            "ix_marketplace_listing_summaries_marketplace_last_seen");
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddMarketplaceListQuery(fixture.SampleConfiguration));

    private async Task<MarketplaceListReadModel> GetAsync()
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IMarketplaceListQuery>().GetAsync(CancellationToken.None);
    }

    private async Task<int> ScalarAsync(string commandText)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
#pragma warning disable CA2100 // Every statement is a constant of this class.
        await using var command = new MySqlCommand(commandText, connection);
#pragma warning restore CA2100
        return Convert.ToInt32(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
    }

    private async Task ExecuteAsync(string commandText, params MySqlParameter[] parameters)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
#pragma warning disable CA2100 // Every statement is a constant of this class; values are parameters.
        await using var command = new MySqlCommand(commandText, connection);
#pragma warning restore CA2100
        command.Parameters.AddRange(parameters);
        await command.ExecuteNonQueryAsync();
    }
}
