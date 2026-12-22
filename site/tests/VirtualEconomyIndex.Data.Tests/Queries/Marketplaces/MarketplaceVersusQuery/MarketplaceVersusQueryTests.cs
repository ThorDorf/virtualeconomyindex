using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Marketplaces.MarketplaceVersusQuery;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MarketplaceVersusQueryTests : IClassFixture<MarketplaceVersusQueryDatabaseReset>
{
    private const int StatementBudget = 4;

    private readonly DatabaseFixture fixture;

    public MarketplaceVersusQueryTests(DatabaseFixture fixture, MarketplaceVersusQueryDatabaseReset databaseReset)
    {
        this.fixture = fixture;
        databaseReset.Fixture = fixture;
    }

    [Fact]
    public async Task QueryResolvesAfterRegistration()
    {
        await using var provider = CreateProvider();

        Assert.NotNull(provider.GetRequiredService<IMarketplaceVersusQuery>());
    }

    [Fact]
    public async Task SkinportAgainstWaxpeerHasAnOverlapAndTheFeesOfBoth()
    {
        var versus = await GetAsync("skinport", "waxpeer");

        Assert.NotNull(versus);
        Assert.Equal("skinport", versus.First.Slug);
        Assert.Equal("waxpeer", versus.Second.Slug);
        Assert.Equal(8m, versus.First.Fees.Schedule.SellerFeePercent);
        Assert.Equal(6m, versus.Second.Fees.Schedule.SellerFeePercent);
        Assert.Equal(2m, versus.Second.Fees.Schedule.BuyerFeePercent);
        Assert.True(versus.IsCanonicalOrder);
        Assert.True(versus.OverlapCount > 100, $"The overlap is {versus.OverlapCount}.");
        Assert.NotNull(versus.AveragePriceDifferencePercent);
        Assert.NotNull(versus.MedianPriceDifferencePercent);
        Assert.True(versus.CheaperCountFirst + versus.CheaperCountSecond <= versus.OverlapCount);
        Assert.True(versus.CheaperCountSecond >= 1);
    }

    [Fact]
    public async Task ThePinnedVariantCountsForWaxpeerAsCheaper()
    {
        var versus = await GetAsync("skinport", "waxpeer");

        Assert.NotNull(versus);
        const string pinnedVariantCondition =
            "variant_identifier = (SELECT variant.identifier FROM item_variants variant JOIN items item ON item.identifier = variant.item_identifier WHERE item.slug = 'ak-47-redline' AND variant.slug = 'field-tested')";
        Assert.Equal(31.20m, await ScalarAsync<decimal>($"SELECT lowest_price FROM marketplace_listing_summaries WHERE marketplace_identifier = (SELECT identifier FROM marketplaces WHERE slug = 'skinport') AND {pinnedVariantCondition}"));
        Assert.Equal(30.85m, await ScalarAsync<decimal>($"SELECT lowest_price FROM marketplace_listing_summaries WHERE marketplace_identifier = (SELECT identifier FROM marketplaces WHERE slug = 'waxpeer') AND {pinnedVariantCondition}"));

        var expectedCheaperSecond = await ScalarAsync<long>(
            "SELECT COUNT(*) FROM marketplace_listing_summaries first JOIN marketplace_listing_summaries second ON second.variant_identifier = first.variant_identifier "
            + "WHERE first.marketplace_identifier = (SELECT identifier FROM marketplaces WHERE slug = 'skinport') AND second.marketplace_identifier = (SELECT identifier FROM marketplaces WHERE slug = 'waxpeer') "
            + "AND first.last_seen_at_utc >= '2027-01-01 11:00:00' AND second.last_seen_at_utc >= '2027-01-01 11:00:00' AND second.lowest_price < first.lowest_price");
        Assert.Equal(expectedCheaperSecond, versus.CheaperCountSecond);
        Assert.True(versus.CheaperCountSecond >= 1);
    }

    [Fact]
    public async Task SampleItemsAreAtMostFiftyLargestGapFirst()
    {
        var versus = await GetAsync("skinport", "waxpeer");

        Assert.NotNull(versus);
        Assert.NotEmpty(versus.SampleItems);
        Assert.True(versus.SampleItems.Count <= 50);
        Assert.All(versus.SampleItems, sample =>
        {
            Assert.Equal("cs2", sample.GameSlug);
            Assert.True(sample.FirstPrice.Amount >= 1m && sample.SecondPrice.Amount >= 1m, "Cent items make every gap look large.");
        });
        var gaps = versus.SampleItems
            .Select(sample => Math.Round(Math.Abs(sample.FirstPrice.Amount - sample.SecondPrice.Amount) / Math.Max(sample.FirstPrice.Amount, sample.SecondPrice.Amount), 3))
            .ToArray();
        Assert.Equal(gaps.OrderByDescending(gap => gap).ToArray(), gaps);
    }

    [Fact]
    public async Task ASinglePriceFarFromTheReferencePriceIsNoSampleItem()
    {
        const string condition = "slug = 'field-tested' AND item_identifier = (SELECT identifier FROM items WHERE slug = 'ak-47-redline')";
        const string update = "UPDATE marketplace_listing_summaries SET lowest_price = {0} WHERE marketplace_identifier = (SELECT identifier FROM marketplaces WHERE slug = 'waxpeer') AND variant_identifier = (SELECT identifier FROM item_variants WHERE " + condition + ")";

        // The reference price is 31.65: 20.00 is a real gap, 1.00 a mistake of one seller.
        await ExecuteAsync(update.Replace("{0}", "20.00", StringComparison.Ordinal));
        try
        {
            Assert.Contains((await GetAsync("skinport", "waxpeer"))!.SampleItems, IsRedline);

            await ExecuteAsync(update.Replace("{0}", "1.00", StringComparison.Ordinal));
            Assert.DoesNotContain((await GetAsync("skinport", "waxpeer"))!.SampleItems, IsRedline);
        }
        finally
        {
            await ExecuteAsync(update.Replace("{0}", "30.85", StringComparison.Ordinal));
        }

        static bool IsRedline(MarketplaceVersusSampleItemReadModel sample) => sample.ItemSlug == "ak-47-redline" && sample.VariantLabel == "Field-Tested";
    }

    [Fact]
    public async Task SwappingTheOrderMirrorsTheFigures()
    {
        var forward = await GetAsync("skinport", "waxpeer");
        var reverse = await GetAsync("waxpeer", "skinport");

        Assert.NotNull(forward);
        Assert.NotNull(reverse);
        Assert.True(forward.IsCanonicalOrder);
        Assert.False(reverse.IsCanonicalOrder);
        Assert.Equal(forward.OverlapCount, reverse.OverlapCount);
        Assert.Equal(forward.CheaperCountFirst, reverse.CheaperCountSecond);
        Assert.Equal(forward.CheaperCountSecond, reverse.CheaperCountFirst);
        Assert.Equal(forward.First.Slug, reverse.Second.Slug);
        Assert.True(forward.AveragePriceDifferencePercent * reverse.AveragePriceDifferencePercent <= 0m);
    }

    [Fact]
    public async Task TheSameSlugTwiceIsNull()
    {
        Assert.Null(await GetAsync("skinport", "skinport"));
    }

    [Fact]
    public async Task AnUnknownSlugIsNull()
    {
        Assert.Null(await GetAsync("skinport", "no-such-marketplace"));
        Assert.Null(await GetAsync("no-such-marketplace", "waxpeer"));
    }

    [Fact]
    public async Task AnUndisplayedMarketplaceIsNull()
    {
        await ExecuteAsync("UPDATE marketplaces SET is_displayed = 0 WHERE slug = 'waxpeer'");

        try
        {
            Assert.Null(await GetAsync("skinport", "waxpeer"));
        }
        finally
        {
            await ExecuteAsync("UPDATE marketplaces SET is_displayed = 1 WHERE slug = 'waxpeer'");
        }
    }

    [Fact]
    public async Task RunsAtMostFourStatementsAndNoneWhenCached()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IMarketplaceVersusQuery>();

        fixture.StatementCounter.Reset();
        var first = await query.GetAsync("skinport", "waxpeer", CancellationToken.None);
        var statementsOfFirstCall = fixture.StatementCounter.Count;
        var second = await query.GetAsync("skinport", "waxpeer", CancellationToken.None);

        Assert.NotNull(first);
        Assert.True(statementsOfFirstCall <= StatementBudget, $"The query ran {statementsOfFirstCall} statements.");
        Assert.NotNull(second);
        Assert.Equal(first.OverlapCount, second.OverlapCount);
        Assert.Equal(statementsOfFirstCall, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task PlanUsesTheMarketplaceLastSeenIndexOfListingSummaries()
    {
        await using var context = fixture.CreateContext();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT variant_identifier FROM marketplace_listing_summaries WHERE marketplace_identifier = 1 AND last_seen_at_utc >= '2027-01-01 06:00:00'",
            "marketplace_listing_summaries",
            "ix_marketplace_listing_summaries_marketplace_last_seen");
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddMarketplaceVersusQuery(fixture.SampleConfiguration));

    private async Task<MarketplaceVersusReadModel?> GetAsync(string firstSlug, string secondSlug)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IMarketplaceVersusQuery>().GetAsync(firstSlug, secondSlug, CancellationToken.None);
    }

    private async Task ExecuteAsync(string commandText)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
#pragma warning disable CA2100 // Every statement is a constant of this class.
        await using var command = new MySqlCommand(commandText, connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync();
    }

    private async Task<T> ScalarAsync<T>(string commandText)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
#pragma warning disable CA2100 // Every statement is a constant of this class.
        await using var command = new MySqlCommand(commandText, connection);
#pragma warning restore CA2100
        return (T)Convert.ChangeType((await command.ExecuteScalarAsync())!, typeof(T), System.Globalization.CultureInfo.InvariantCulture);
    }
}
