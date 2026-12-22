using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Home;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Home;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class HomePageQueryTests
{
    private readonly DatabaseFixture fixture;

    public HomePageQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task HomePageHasOneGameWithItsCapitalisationAndChange()
    {
        var home = await GetAsync();

        var game = Assert.Single(home.Games);
        Assert.Equal("cs2", game.Slug);
        Assert.Equal(40, game.ItemCount);
        Assert.Equal(40, home.ItemCount);
        Assert.NotNull(game.LatestListedCapitalisation);
        Assert.True(game.LatestListedCapitalisation > 0m);
        Assert.NotNull(game.CapitalisationChangePercent24Hours);
    }

    [Fact]
    public async Task HomePageHasTwoLiveIndexesAndNinetySparklinePoints()
    {
        var home = await GetAsync();

        Assert.Equal(2, home.Indexes.Count);
        var index = Assert.Single(home.Indexes, candidate => candidate.Slug == "cs2-100");
        Assert.Equal(1042.37m, index.Value);
        Assert.Equal(1038.11m, index.PreviousCloseValue);
        Assert.Equal(0.4104m, index.ChangePercent);
        Assert.Equal(90, index.Sparkline.Count);
        Assert.Equal(
            index.Sparkline.OrderBy(point => point.Date).Select(point => point.Date),
            index.Sparkline.Select(point => point.Date));
        Assert.Equal(90, index.Sparkline.Select(point => point.Date).Distinct().Count());
        Assert.Equal(1038.11m, index.Sparkline[^1].Value);
        Assert.All(home.Indexes, candidate => Assert.Equal(90, candidate.Sparkline.Count));
    }

    [Fact]
    public async Task HomePageHasFiveGainersAndFiveLosersOrderedByPosition()
    {
        var home = await GetAsync();

        Assert.Equal(5, home.Gainers.Count);
        Assert.Equal(5, home.Losers.Count);
        Assert.Equal([1, 2, 3, 4, 5], home.Gainers.Select(mover => mover.Position));
        Assert.Equal([1, 2, 3, 4, 5], home.Losers.Select(mover => mover.Position));
        Assert.All(home.Gainers, mover => Assert.True(mover.ChangePercent > 0m));
        Assert.All(home.Losers, mover => Assert.True(mover.ChangePercent < 0m));
        Assert.Equal(
            home.Gainers.OrderByDescending(mover => mover.ChangePercent).Select(mover => mover.ChangePercent),
            home.Gainers.Select(mover => mover.ChangePercent));
        Assert.Equal(
            home.Losers.OrderBy(mover => mover.ChangePercent).Select(mover => mover.ChangePercent),
            home.Losers.Select(mover => mover.ChangePercent));
        Assert.All(home.Gainers.Concat(home.Losers), mover =>
        {
            Assert.Equal("cs2", mover.GameSlug);
            Assert.Equal("USD", mover.Price.CurrencyCode);
            Assert.Null(mover.Price.MarketplaceName);
            Assert.Equal(DateTimeKind.Utc, mover.Price.ObservedAtUtc.Kind);
        });
    }

    [Fact]
    public async Task HomePageHasAtMostFiftyTopItemsInDescendingListedValue()
    {
        var home = await GetAsync();

        Assert.InRange(home.TopItems.Count, 1, 50);
        Assert.Equal(
            home.TopItems.OrderByDescending(item => item.ListedValue).Select(item => item.ListedValue),
            home.TopItems.Select(item => item.ListedValue));
        Assert.Equal(Enumerable.Range(1, home.TopItems.Count), home.TopItems.Select(item => item.Rank));

        Assert.DoesNotContain(home.TopItems, item => item.ItemSlug == "kilowatt-case" || item.ItemSlug.StartsWith("sticker-", StringComparison.Ordinal));

        var redline = Assert.Single(home.TopItems, item => item.ItemSlug == "ak-47-redline");
        Assert.Equal(31.65m, redline.ReferencePrice.Amount);
        Assert.Equal(5741.45m, redline.ListedValue);
        Assert.Equal(0.7962m, redline.ChangePercent24Hours);
        Assert.Equal(5.1495m, redline.ChangePercent7Days);
        Assert.Equal(-4.0909m, redline.ChangePercent30Days);
        Assert.Null(redline.ReferencePrice.MarketplaceSlug);
    }

    [Fact]
    public async Task AnItemPricedByFewerThanThreeMarketplacesIsNoTopItem()
    {
        var home = await GetAsync();
        await using var context = fixture.CreateContext();
        var slugs = home.TopItems.Select(item => item.ItemSlug).ToList();

        var counts = await context.Set<ReferencePrice>()
            .Where(price => context.Set<Item>().Any(item => slugs.Contains(item.Slug) && item.DefaultVariantIdentifier == price.VariantIdentifier))
            .Select(price => price.MarketplaceCount)
            .ToListAsync();

        Assert.NotEmpty(counts);
        Assert.All(counts, count => Assert.True(count >= 3));
    }

    [Fact]
    public async Task HomePageHasTwoArticlesNewestFirstAndTheDisplayedMarketplaces()
    {
        var home = await GetAsync();

        Assert.Equal(2, home.LatestContent.Count);
        Assert.Equal(
            home.LatestContent.OrderByDescending(article => article.PublishedOn).Select(article => article.PublishedOn),
            home.LatestContent.Select(article => article.PublishedOn));
        Assert.All(home.LatestContent, article => Assert.StartsWith("/", article.Path));
        Assert.Equal(4, home.MarketplaceCount);
    }

    [Fact]
    public async Task UncachedReadStaysWithinEightStatementsAndCachedReadRunsNone()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IHomePageQuery>();

        fixture.StatementCounter.Reset();
        var home = await query.GetAsync(CancellationToken.None);
        var uncachedCount = fixture.StatementCounter.Count;

        fixture.StatementCounter.Reset();
        var cachedHome = await query.GetAsync(CancellationToken.None);

        Assert.InRange(uncachedCount, 1, 8);
        Assert.Equal(home.Games, cachedHome.Games);
        Assert.Equal(home.ItemCount, cachedHome.ItemCount);
        Assert.Equal(0, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task MoversReadCanUseTheGameWindowDirectionAndPositionKey()
    {
        await using var context = fixture.CreateContext();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT * FROM movers_snapshots WHERE game_identifier = 1 AND window_key = '24-hours' AND direction = 'Gainers' ORDER BY position LIMIT 5",
            "movers_snapshots",
            "uq_movers_snapshots_game_window_direction_position");
    }

    [Fact]
    public async Task QueryResolvesAfterRegistration()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();

        Assert.IsType<HomePageQuery>(scope.ServiceProvider.GetRequiredService<IHomePageQuery>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>());
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddHomePageQuery(fixture.SampleConfiguration));

    private async Task<HomePageReadModel> GetAsync()
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IHomePageQuery>().GetAsync(CancellationToken.None);
    }
}
