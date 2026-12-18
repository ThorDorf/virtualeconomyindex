using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class VariantPageQueryTests
{
    private const string GameSlug = "cs2";
    private const string RedlineSlug = "ak-47-redline";
    private const string FieldTestedSlug = "field-tested";

    private readonly DatabaseFixture fixture;

    public VariantPageQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task FieldTestedRedlineHasItsReferencePriceAndMarketplaceRows()
    {
        var page = await GetAsync(GameSlug, RedlineSlug, FieldTestedSlug);

        Assert.NotNull(page);
        Assert.Equal(GameSlug, page.Game.Slug);
        Assert.Equal(RedlineSlug, page.Item.Slug);
        Assert.Equal("AK-47 | Redline", page.Item.Name);
        Assert.Equal(FieldTestedSlug, page.Variant.Slug);
        Assert.Contains("FieldTested", page.Variant.AttributesJson, StringComparison.Ordinal);
        // The sample data has no page state row of page type Variant, so the page is Hidden.
        Assert.Equal(IndexState.Hidden, page.IndexState);
        Assert.NotNull(page.ReferencePrice);
        Assert.Equal(31.65m, page.ReferencePrice.Amount);
        Assert.Equal("USD", page.ReferencePrice.CurrencyCode);
        Assert.Null(page.ReferencePrice.MarketplaceName);
        Assert.Equal(DateTimeKind.Utc, page.ReferencePrice.ObservedAtUtc.Kind);
        Assert.Equal(4.3760m, page.SpreadPercent);
        Assert.Equal(70, page.LiquidityScore);
        Assert.Equal(0.7962m, page.ChangePercent24Hours);
        Assert.Equal(5.1495m, page.ChangePercent7Days);
        Assert.Equal(-4.0909m, page.ChangePercent30Days);
        Assert.Equal(4, page.Marketplaces.Count);
        Assert.Equal("waxpeer", page.Marketplaces.Single(row => row.ListedAsk.Amount == 30.85m).MarketplaceSlug);
    }

    [Fact]
    public async Task StatisticsCoverTheFourPeriods()
    {
        var page = await GetAsync(GameSlug, RedlineSlug, FieldTestedSlug);

        Assert.NotNull(page);
        Assert.Equal([7, 30, 90, 365], page.Statistics.Select(statistics => statistics.Days));

        var sevenDays = page.Statistics[0];
        Assert.Equal(5.1495m, sevenDays.ChangePercent);
        Assert.True(sevenDays.HasFullPeriod);
        Assert.True(sevenDays.Low <= sevenDays.Average && sevenDays.Average <= sevenDays.High);
        Assert.True(sevenDays.Low <= 30.10m);

        var thirtyDays = page.Statistics[1];
        Assert.Equal(-4.0909m, thirtyDays.ChangePercent);
        Assert.True(thirtyDays.HasFullPeriod);
        Assert.True(thirtyDays.High >= 31.65m);
        Assert.True(thirtyDays.Low <= 31.65m);

        Assert.True(page.Statistics[2].HasFullPeriod);

        var yearly = page.Statistics[3];
        Assert.False(yearly.HasFullPeriod);
        Assert.Null(yearly.ChangePercent);
        Assert.NotNull(yearly.High);
        Assert.NotNull(yearly.Average);
    }

    [Theory]
    [InlineData(GameSlug, RedlineSlug, "no-such-variant")]
    [InlineData(GameSlug, "no-such-item", FieldTestedSlug)]
    [InlineData("no-such-game", RedlineSlug, FieldTestedSlug)]
    public async Task UnknownSlugReturnsNull(string gameSlug, string itemSlug, string variantSlug)
    {
        var page = await GetAsync(gameSlug, itemSlug, variantSlug);

        Assert.Null(page);
    }

    [Fact]
    public async Task UncachedReadStaysWithinFiveStatementsAndCachedReadRunsNone()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IVariantPageQuery>();

        fixture.StatementCounter.Reset();
        var page = await query.GetAsync(GameSlug, RedlineSlug, FieldTestedSlug, CancellationToken.None);
        var uncachedCount = fixture.StatementCounter.Count;

        fixture.StatementCounter.Reset();
        var cachedPage = await query.GetAsync(GameSlug, RedlineSlug, FieldTestedSlug, CancellationToken.None);

        Assert.NotNull(page);
        Assert.NotNull(cachedPage);
        Assert.InRange(uncachedCount, 1, 5);
        Assert.Equal(0, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task VariantLookupCanUseTheItemAndSlugKey()
    {
        await using var context = fixture.CreateContext();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT identifier FROM item_variants WHERE item_identifier = 1 AND slug = 'field-tested'",
            "item_variants",
            "uq_item_variants_item_identifier_slug");
    }

    [Fact]
    public async Task QueryResolvesAfterRegistration()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();

        Assert.IsAssignableFrom<IVariantPageQuery>(scope.ServiceProvider.GetRequiredService<IVariantPageQuery>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>());
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddVariantPageQuery(fixture.SampleConfiguration));

    private async Task<VariantPageReadModel?> GetAsync(string gameSlug, string itemSlug, string variantSlug)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IVariantPageQuery>().GetAsync(gameSlug, itemSlug, variantSlug, CancellationToken.None);
    }
}
