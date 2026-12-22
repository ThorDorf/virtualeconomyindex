using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Data.Queries.Marketplaces;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Marketplaces.MarketplacePageQuery;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MarketplacePageQueryTests : IClassFixture<MarketplacePageQueryDatabaseReset>
{
    private const string PinnedSlug = "skinport";
    private const int StatementBudget = 6;

    private readonly DatabaseFixture fixture;

    public MarketplacePageQueryTests(DatabaseFixture fixture, MarketplacePageQueryDatabaseReset databaseReset)
    {
        this.fixture = fixture;
        databaseReset.Fixture = fixture;
    }

    [Fact]
    public async Task QueryResolvesAfterRegistration()
    {
        await using var provider = CreateProvider();

        Assert.NotNull(provider.GetRequiredService<IMarketplacePageQuery>());
    }

    [Fact]
    public async Task SkinportHasFeesCoverageProfileAndThreeOtherMarketplaces()
    {
        var page = await GetAsync(PinnedSlug);

        Assert.NotNull(page);
        Assert.Equal("skinport", page.Marketplace.Slug);
        Assert.Equal("Skinport", page.Marketplace.ConnectorName);
        Assert.False(string.IsNullOrWhiteSpace(page.Marketplace.WebsiteUrl));
        Assert.Equal(8m, page.Fees.Schedule.SellerFeePercent);
        Assert.Equal(0m, page.Fees.Schedule.BuyerFeePercent);
        Assert.Equal(page.Marketplace.ConnectorName, page.Fees.ConnectorName);
        Assert.Equal(IndexState.Indexable, page.IndexState);

        var coverage = Assert.Single(page.CoverageByGame);
        Assert.Equal("cs2", coverage.GameSlug);
        Assert.True(coverage.PricedVariantCount > 0);
        Assert.True(coverage.VariantCount >= coverage.PricedVariantCount);

        Assert.NotNull(page.ProfileContent);
        Assert.Equal("/marketplaces/skinport/", page.ProfileContent.UrlPath);
        Assert.Equal("content/marketplaces/skinport.md", page.ProfileContent.SourcePath);
        Assert.Equal("Skinport", page.ProfileContent.Title);

        Assert.Equal(
            ["bitskins", "steam-community-market", "waxpeer"],
            page.OtherMarketplaces.Select(other => other.Slug).OrderBy(slug => slug, StringComparer.Ordinal).ToArray());
        Assert.Equal(3, page.OtherMarketplaces.Count);
        Assert.Empty(page.CheapestShareHistory);
        Assert.InRange(page.CheapestShare, 0m, 1m);
    }

    [Fact]
    public async Task CheapestItemsHaveANonNegativeSavingLargestFirst()
    {
        var page = await GetAsync(PinnedSlug);

        Assert.NotNull(page);
        Assert.NotEmpty(page.CheapestItems);
        Assert.True(page.CheapestItems.Count <= 20);
        Assert.All(page.CheapestItems, item =>
        {
            Assert.True(item.SavingPercent >= 0m);
            Assert.True(item.Price.Amount <= item.SecondLowestPrice.Amount);
            Assert.Equal("skinport", item.Price.MarketplaceSlug);
            Assert.Equal("USD", item.Price.CurrencyCode);
            Assert.Equal(DateTimeKind.Utc, item.Price.ObservedAtUtc.Kind);
            Assert.Equal("cs2", item.GameSlug);
            Assert.True(item.Price.Amount >= 1m, "Cent items make every saving look large.");
        });
        Assert.Equal(
            page.CheapestItems.Select(item => item.SavingPercent).OrderByDescending(saving => saving).ToArray(),
            page.CheapestItems.Select(item => item.SavingPercent).ToArray());
    }

    [Fact]
    public async Task WaxpeerHasBuyerAndSellerFeesAndNoProfileContent()
    {
        var page = await GetAsync("waxpeer");

        Assert.NotNull(page);
        Assert.Equal(2m, page.Fees.Schedule.BuyerFeePercent);
        Assert.Equal(6m, page.Fees.Schedule.SellerFeePercent);
        Assert.True(page.Fees.IsConfirmed);
        Assert.Null(page.ProfileContent);
    }

    [Fact]
    public async Task CheapestSharesOfAllMarketplacesSumToOne()
    {
        var shares = new List<decimal>();
        foreach (var slug in new[] { "skinport", "waxpeer", "bitskins", "steam-community-market" })
        {
            var page = await GetAsync(slug);
            Assert.NotNull(page);
            shares.Add(page.CheapestShare);
        }

        Assert.InRange(shares.Sum(), 0.9999m, 1.0001m);
    }

    [Fact]
    public async Task UnknownSlugIsNull()
    {
        Assert.Null(await GetAsync("no-such-marketplace"));
    }

    [Fact]
    public async Task UndisplayedMarketplaceIsNullAndAbsentFromTheOthers()
    {
        await ExecuteAsync("UPDATE marketplaces SET is_displayed = 0 WHERE slug = 'waxpeer'");

        try
        {
            Assert.Null(await GetAsync("waxpeer"));
            var page = await GetAsync(PinnedSlug);
            Assert.NotNull(page);
            Assert.DoesNotContain(page.OtherMarketplaces, other => other.Slug == "waxpeer");
            Assert.Equal(2, page.OtherMarketplaces.Count);
        }
        finally
        {
            await ExecuteAsync("UPDATE marketplaces SET is_displayed = 1 WHERE slug = 'waxpeer'");
        }
    }

    [Fact]
    public async Task RunsAtMostSixStatementsAndNoneWhenCached()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IMarketplacePageQuery>();

        fixture.StatementCounter.Reset();
        var first = await query.GetAsync(PinnedSlug, CancellationToken.None);
        var statementsOfFirstCall = fixture.StatementCounter.Count;
        var second = await query.GetAsync(PinnedSlug, CancellationToken.None);

        Assert.NotNull(first);
        Assert.True(statementsOfFirstCall <= StatementBudget, $"The query ran {statementsOfFirstCall} statements.");
        Assert.NotNull(second);
        Assert.Equal(first.CheapestShare, second.CheapestShare);
        Assert.Equal(statementsOfFirstCall, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task PlanUsesTheUniqueSlugKeyOfMarketplaces()
    {
        await using var context = fixture.CreateContext();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT identifier FROM marketplaces WHERE slug = 'skinport'",
            "marketplaces",
            "uq_marketplaces_slug");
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
        fixture.CreateServiceProvider(services => services.AddMarketplacePageQuery(fixture.SampleConfiguration));

    private async Task<MarketplacePageReadModel?> GetAsync(string marketplaceSlug)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IMarketplacePageQuery>().GetAsync(marketplaceSlug, CancellationToken.None);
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
}
