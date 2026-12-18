using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class GameHubQueryTests
{
    private const string GameSlug = "cs2";

    private readonly DatabaseFixture fixture;

    public GameHubQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task HubHasTheGameAndTenCategoriesInOrder()
    {
        var hub = await GetAsync(GameSlug);

        Assert.NotNull(hub);
        Assert.Equal(GameSlug, hub.Game.Slug);
        Assert.Equal(10, hub.Categories.Count);

        var weapon = Assert.Single(hub.Categories, category => category.Path == "rifles/ak-47");
        Assert.Equal(2, weapon.Depth);
        Assert.True(weapon.ItemCount > 0);
        var rifles = Assert.Single(hub.Categories, category => category.Path == "rifles");
        Assert.Equal(1, rifles.Depth);
    }

    [Fact]
    public async Task HubHasTwoLiveIndexesWithTheChangeAgainstThePreviousClose()
    {
        var hub = await GetAsync(GameSlug);

        Assert.NotNull(hub);
        Assert.Equal(2, hub.Indexes.Count);
        var index = Assert.Single(hub.Indexes, candidate => candidate.Slug == "cs2-100");
        Assert.Equal(1042.37m, index.Value);
        Assert.Equal(1038.11m, index.PreviousCloseValue);
        Assert.Equal(0.4104m, index.ChangePercent);
        Assert.Contains(hub.Indexes, candidate => candidate.Slug == "cs2-case-index");
    }

    [Fact]
    public async Task HubHasThirtyCapitalisationPointsInAscendingDateOrder()
    {
        var hub = await GetAsync(GameSlug);

        Assert.NotNull(hub);
        Assert.Equal(30, hub.CapitalisationSeries.Count);
        Assert.Equal(
            hub.CapitalisationSeries.OrderBy(point => point.Date).Select(point => point.Date),
            hub.CapitalisationSeries.Select(point => point.Date));
        Assert.Equal(30, hub.CapitalisationSeries.Select(point => point.Date).Distinct().Count());
        Assert.All(hub.CapitalisationSeries, point => Assert.True(point.ListedValue > 0m));
        Assert.Equal(new DateOnly(2027, 1, 1), hub.CapitalisationSeries[^1].Date);
    }

    [Fact]
    public async Task HubHasFiveGainersAndFiveLosersOfTheLastDay()
    {
        var hub = await GetAsync(GameSlug);

        Assert.NotNull(hub);
        Assert.Equal(5, hub.Gainers.Count);
        Assert.Equal(5, hub.Losers.Count);
        Assert.Equal([1, 2, 3, 4, 5], hub.Gainers.Select(mover => mover.Position));
        Assert.Equal([1, 2, 3, 4, 5], hub.Losers.Select(mover => mover.Position));
        Assert.All(hub.Gainers, mover => Assert.True(mover.ChangePercent > 0m));
        Assert.All(hub.Losers, mover => Assert.True(mover.ChangePercent < 0m));
        Assert.Equal(
            hub.Gainers.OrderByDescending(mover => mover.ChangePercent).Select(mover => mover.ChangePercent),
            hub.Gainers.Select(mover => mover.ChangePercent));
        Assert.All(hub.Gainers.Concat(hub.Losers), mover =>
        {
            Assert.Equal("USD", mover.Price.CurrencyCode);
            Assert.Null(mover.Price.MarketplaceName);
            Assert.Null(mover.Price.MarketplaceSlug);
            Assert.Equal(DateTimeKind.Utc, mover.Price.ObservedAtUtc.Kind);
        });
    }

    [Fact]
    public async Task HubHasTheSixNewestItemsAndThreeContainers()
    {
        var hub = await GetAsync(GameSlug);

        Assert.NotNull(hub);
        Assert.Equal(6, hub.NewestItems.Count);
        Assert.Equal(
            hub.NewestItems.OrderByDescending(item => item.ReleasedOn).Select(item => item.ReleasedOn),
            hub.NewestItems.Select(item => item.ReleasedOn));
        Assert.DoesNotContain(hub.NewestItems, item => item.Slug is "kilowatt-case" or "operation-phoenix-weapon-case");

        Assert.Equal(3, hub.NewestContainers.Count);
        var kilowatt = Assert.Single(hub.NewestContainers, container => container.Slug == "kilowatt-case");
        Assert.NotNull(kilowatt.ReferencePrice);
        Assert.Equal(0.90m, kilowatt.ReferencePrice.Amount);
        Assert.Equal("USD", kilowatt.ReferencePrice.CurrencyCode);
        Assert.Equal(0.8496m, kilowatt.ReturnRatio);
        Assert.Equal("Case", kilowatt.ContainerType);
    }

    [Fact]
    public async Task UnknownSlugReturnsNull()
    {
        var hub = await GetAsync("no-such-game");

        Assert.Null(hub);
    }

    [Fact]
    public async Task UncachedReadStaysWithinSevenStatementsAndCachedReadRunsNone()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IGameHubQuery>();

        fixture.StatementCounter.Reset();
        var hub = await query.GetAsync(GameSlug, CancellationToken.None);
        var uncachedCount = fixture.StatementCounter.Count;

        fixture.StatementCounter.Reset();
        var cachedHub = await query.GetAsync(GameSlug, CancellationToken.None);

        Assert.NotNull(hub);
        Assert.InRange(uncachedCount, 1, 7);
        Assert.NotNull(cachedHub);
        Assert.Equal(hub.Game, cachedHub.Game);
        Assert.Equal(0, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task CategoryReadCanUseTheGameAndPathKey()
    {
        await using var context = fixture.CreateContext();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT * FROM item_categories WHERE game_identifier = 1 ORDER BY path",
            "item_categories",
            "uq_item_categories_game_identifier_path");
    }

    [Fact]
    public async Task QueryResolvesAfterRegistration()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();

        Assert.IsType<GameHubQuery>(scope.ServiceProvider.GetRequiredService<IGameHubQuery>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>());
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddGameHubQuery(fixture.SampleConfiguration));

    private async Task<GameHubReadModel?> GetAsync(string gameSlug)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IGameHubQuery>().GetAsync(gameSlug, CancellationToken.None);
    }
}
