using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Pricing.MarketplaceComparisonQuery;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MarketplaceComparisonQueryTests : IClassFixture<MarketplaceComparisonQueryDatabaseReset>
{
    private const string PinnedItemSlug = "ak-47-redline";
    private const string PinnedVariantSlug = "field-tested";
    private const int UnknownVariantIdentifier = 999_999_999;

    private static readonly DateTime ConfirmedAtUtc = new(2027, 1, 1, 11, 55, 0, DateTimeKind.Utc);

    private readonly DatabaseFixture fixture;

    public MarketplaceComparisonQueryTests(DatabaseFixture fixture, MarketplaceComparisonQueryDatabaseReset databaseReset)
    {
        this.fixture = fixture;
        databaseReset.Fixture = fixture;
    }

    [Fact]
    public async Task QueryResolvesAfterRegistration()
    {
        await using var provider = CreateProvider();

        Assert.NotNull(provider.GetRequiredService<IMarketplaceComparisonQuery>());
    }

    [Fact]
    public async Task PinnedVariantIsOrderedByTotalBuyerPrice()
    {
        var variantIdentifier = await FindVariantIdentifierAsync(PinnedItemSlug, PinnedVariantSlug);

        var comparison = await GetAsync(variantIdentifier);

        Assert.NotNull(comparison);
        Assert.Equal(variantIdentifier, comparison.VariantIdentifier);
        Assert.Equal(
            ["skinport", "waxpeer", "bitskins", "steam-community-market"],
            comparison.Rows.Select(row => row.MarketplaceSlug).ToArray());
        Assert.Equal([31.20m, 30.85m, 32.10m, 35.40m], comparison.Rows.Select(row => row.ListedAsk.Amount).ToArray());
        Assert.Equal([31.20m, 31.47m, 32.10m, 35.40m], comparison.Rows.Select(row => row.TotalBuyerPrice!.Amount).ToArray());
        Assert.Equal([28.70m, 29.00m, 28.89m, 30.79m], comparison.Rows.Select(row => row.SellerProceeds!.Amount).ToArray());
        Assert.Equal([0m, 2m, 0m, 0m], comparison.Rows.Select(row => row.BuyerFeePercent).ToArray());
        Assert.Equal([12, 5, 8, 140], comparison.Rows.Select(row => row.Quantity).ToArray());
        Assert.All(comparison.Rows, row =>
        {
            Assert.Equal(PriceFreshness.Current, row.Freshness);
            Assert.True(row.IsFeeConfirmed);
            Assert.Equal("USD", row.ListedAsk.CurrencyCode);
            Assert.Equal(row.MarketplaceName, row.ListedAsk.MarketplaceName);
            Assert.Equal(row.MarketplaceSlug, row.TotalBuyerPrice!.MarketplaceSlug);
            Assert.Equal(ConfirmedAtUtc, row.ListedAsk.ObservedAtUtc);
            Assert.Equal(DateTimeKind.Utc, row.ListedAsk.ObservedAtUtc.Kind);
        });

        var steam = comparison.Rows[3];
        Assert.Equal("SteamCommunityMarket", steam.MarketplaceConnectorName);
        Assert.Equal(MarketplaceType.CommunityMarket, steam.MarketplaceType);
        Assert.Equal(29.50m, steam.HighestBuyOrderPrice!.Amount);
        Assert.Null(comparison.Rows[0].HighestBuyOrderPrice);
    }

    [Fact]
    public async Task AMarketplaceWithoutAConfirmedFeeHasNoTotalAndIsPlacedByItsListedAsk()
    {
        var variantIdentifier = await FindVariantIdentifierAsync(PinnedItemSlug, PinnedVariantSlug);
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(fixture.SampleConfiguration)
            .AddInMemoryCollection([new("Marketplaces:Waxpeer:Fees:SourceUrl", string.Empty)])
            .Build();
        await using var provider = fixture.CreateServiceProvider(services =>
            services.AddSingleton<IConfiguration>(configuration).AddMarketplaceComparisonQuery(configuration));

        var comparison = await provider.GetRequiredService<IMarketplaceComparisonQuery>().GetAsync(variantIdentifier, CancellationToken.None);

        Assert.Equal(["waxpeer", "skinport", "bitskins", "steam-community-market"], comparison!.Rows.Select(row => row.MarketplaceSlug).ToArray());
        var waxpeer = comparison.Rows[0];
        Assert.Equal(30.85m, waxpeer.ListedAsk.Amount);
        Assert.False(waxpeer.IsFeeConfirmed);
        Assert.Null(waxpeer.BuyerFeePercent);
        Assert.Null(waxpeer.TotalBuyerPrice);
        Assert.Null(waxpeer.SellerProceeds);
    }

    [Fact]
    public async Task UnknownVariantIsNull()
    {
        var comparison = await GetAsync(UnknownVariantIdentifier);

        Assert.Null(comparison);
    }

    [Fact]
    public async Task VariantWithoutPriceHasNoRows()
    {
        var variantIdentifier = await FindAnyVariantIdentifierAsync("charm-lil-ava");

        var comparison = await GetAsync(variantIdentifier);

        Assert.NotNull(comparison);
        Assert.Empty(comparison.Rows);
    }

    [Fact]
    public async Task SummarySevenHoursOldIsStaleAndSeventyThreeHoursOldIsAbsent()
    {
        var variantIdentifier = await FindVariantIdentifierAsync(PinnedItemSlug, PinnedVariantSlug);
        var nowUtc = DatabaseFixture.SampleNowUtc;
        await ExecuteAsync(
            """
            UPDATE marketplace_listing_summaries
            INNER JOIN marketplaces ON marketplaces.identifier = marketplace_listing_summaries.marketplace_identifier
            SET marketplace_listing_summaries.last_seen_at_utc = @lastSeenAtUtc
            WHERE marketplace_listing_summaries.variant_identifier = @variantIdentifier AND marketplaces.slug = @slug
            """,
            new MySqlParameter("@lastSeenAtUtc", nowUtc.AddHours(-7)),
            new MySqlParameter("@variantIdentifier", variantIdentifier),
            new MySqlParameter("@slug", "skinport"));
        await ExecuteAsync(
            """
            UPDATE marketplace_listing_summaries
            INNER JOIN marketplaces ON marketplaces.identifier = marketplace_listing_summaries.marketplace_identifier
            SET marketplace_listing_summaries.last_seen_at_utc = @lastSeenAtUtc
            WHERE marketplace_listing_summaries.variant_identifier = @variantIdentifier AND marketplaces.slug = @slug
            """,
            new MySqlParameter("@lastSeenAtUtc", nowUtc.AddHours(-73)),
            new MySqlParameter("@variantIdentifier", variantIdentifier),
            new MySqlParameter("@slug", "bitskins"));

        try
        {
            var comparison = await GetAsync(variantIdentifier);

            Assert.NotNull(comparison);
            Assert.DoesNotContain(comparison.Rows, row => row.MarketplaceSlug == "bitskins");
            var skinport = Assert.Single(comparison.Rows, row => row.MarketplaceSlug == "skinport");
            Assert.Equal(PriceFreshness.Stale, skinport.Freshness);
            Assert.Equal(nowUtc.AddHours(-7), skinport.ListedAsk.ObservedAtUtc);
            Assert.Equal(3, comparison.Rows.Count);
        }
        finally
        {
            await ExecuteAsync(
                "UPDATE marketplace_listing_summaries SET last_seen_at_utc = @lastSeenAtUtc WHERE variant_identifier = @variantIdentifier",
                new MySqlParameter("@lastSeenAtUtc", ConfirmedAtUtc),
                new MySqlParameter("@variantIdentifier", variantIdentifier));
        }
    }

    [Fact]
    public async Task UndisplayedMarketplaceIsAbsent()
    {
        var variantIdentifier = await FindVariantIdentifierAsync(PinnedItemSlug, PinnedVariantSlug);
        await ExecuteAsync("UPDATE marketplaces SET is_displayed = 0 WHERE slug = 'waxpeer'");

        try
        {
            var comparison = await GetAsync(variantIdentifier);

            Assert.NotNull(comparison);
            Assert.Equal(
                ["skinport", "bitskins", "steam-community-market"],
                comparison.Rows.Select(row => row.MarketplaceSlug).ToArray());
        }
        finally
        {
            await ExecuteAsync("UPDATE marketplaces SET is_displayed = 1 WHERE slug = 'waxpeer'");
        }
    }

    [Fact]
    public async Task RunsAtMostOneStatementAndNoneWhenCached()
    {
        var variantIdentifier = await FindVariantIdentifierAsync(PinnedItemSlug, PinnedVariantSlug);
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IMarketplaceComparisonQuery>();

        fixture.StatementCounter.Reset();
        var first = await query.GetAsync(variantIdentifier, CancellationToken.None);
        var statementsOfFirstCall = fixture.StatementCounter.Count;
        var second = await query.GetAsync(variantIdentifier, CancellationToken.None);

        Assert.NotNull(first);
        Assert.Equal(4, first.Rows.Count);
        Assert.True(statementsOfFirstCall <= 1, $"The query ran {statementsOfFirstCall} statements.");
        Assert.NotNull(second);
        Assert.Equal(
            first.Rows.Select(row => row.TotalBuyerPrice!.Amount).ToArray(),
            second.Rows.Select(row => row.TotalBuyerPrice!.Amount).ToArray());
        Assert.Equal(statementsOfFirstCall, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task PlanUsesThePrimaryKeyOfListingSummaries()
    {
        await using var context = fixture.CreateContext();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT * FROM marketplace_listing_summaries WHERE variant_identifier = 1",
            "marketplace_listing_summaries",
            "PRIMARY");
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddMarketplaceComparisonQuery(fixture.SampleConfiguration));

    private async Task<MarketplaceComparisonReadModel?> GetAsync(int variantIdentifier)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IMarketplaceComparisonQuery>().GetAsync(variantIdentifier, CancellationToken.None);
    }

    private Task<int> FindVariantIdentifierAsync(string itemSlug, string variantSlug) =>
        ScalarAsync(
            """
            SELECT item_variants.identifier
            FROM item_variants
            INNER JOIN items ON items.identifier = item_variants.item_identifier
            WHERE items.slug = @itemSlug AND item_variants.slug = @variantSlug
            """,
            new MySqlParameter("@itemSlug", itemSlug),
            new MySqlParameter("@variantSlug", variantSlug));

    private Task<int> FindAnyVariantIdentifierAsync(string itemSlug) =>
        ScalarAsync(
            """
            SELECT MIN(item_variants.identifier)
            FROM item_variants
            INNER JOIN items ON items.identifier = item_variants.item_identifier
            WHERE items.slug = @itemSlug
            """,
            new MySqlParameter("@itemSlug", itemSlug));

    private async Task<int> ScalarAsync(string commandText, params MySqlParameter[] parameters)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
#pragma warning disable CA2100 // Every statement is a constant of this class; values are parameters.
        await using var command = new MySqlCommand(commandText, connection);
#pragma warning restore CA2100
        command.Parameters.AddRange(parameters);
        var value = await command.ExecuteScalarAsync();
        return value is null or DBNull
            ? throw new InvalidOperationException("The sample entity was not found.")
            : Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture);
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
