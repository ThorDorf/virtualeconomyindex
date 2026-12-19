using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class GameListQueryTests
{
    private const string UnreleasedGameSlug = "gamelist-unreleased-test";

    private readonly DatabaseFixture fixture;

    public GameListQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task ListsCounterStrike2WithItsItemCount()
    {
        await using var provider = CreateProvider();
        var list = await provider.GetRequiredService<IGameListQuery>().GetAsync(CancellationToken.None);

        var game = Assert.Single(list.Games, entry => entry.Slug == "cs2");
        Assert.Equal((short)1, game.GameIdentifier);
        Assert.Equal("Counter-Strike 2", game.Name);
        Assert.Equal("CS2", game.ShortName);
        Assert.Equal(40, game.ItemCount);
    }

    [Fact]
    public async Task UnreleasedGameIsAbsent()
    {
        await using var context = fixture.CreateContext();
        context.Set<Game>().Add(new Game
        {
            Slug = UnreleasedGameSlug,
            Name = "Unreleased Test Game",
            ShortName = "UTG",
            EconomyType = EconomyType.SteamCommunityMarket,
            IsReleased = false,
            SortOrder = 99,
            CreatedAtUtc = fixture.TimeProvider.GetUtcNow().UtcDateTime,
        });
        await context.SaveChangesAsync();

        try
        {
            await using var provider = CreateProvider();
            var list = await provider.GetRequiredService<IGameListQuery>().GetAsync(CancellationToken.None);

            Assert.DoesNotContain(list.Games, entry => entry.Slug == UnreleasedGameSlug);
            Assert.Contains(list.Games, entry => entry.Slug == "cs2");
        }
        finally
        {
            await context.Set<Game>().Where(game => game.Slug == UnreleasedGameSlug).ExecuteDeleteAsync();
            await fixture.ResetAsync();
        }
    }

    [Fact]
    public async Task UncachedReadStaysWithinOneStatementAndCachedReadRunsNone()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IGameListQuery>();

        fixture.StatementCounter.Reset();
        var uncached = await query.GetAsync(CancellationToken.None);
        var uncachedCount = fixture.StatementCounter.Count;

        fixture.StatementCounter.Reset();
        var cached = await query.GetAsync(CancellationToken.None);

        Assert.Equal(1, uncachedCount);
        Assert.Equal(uncached.Games, cached.Games);
        Assert.Equal(0, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task ItemCountUsesTheGameItemsIndex()
    {
        await using var context = fixture.CreateContext();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT COUNT(*) FROM items WHERE game_identifier = 1",
            "items",
            "uq_items_game_identifier_slug");
    }

    [Fact]
    public async Task QueryResolvesAfterRegistration()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();

        Assert.IsType<GameListQuery>(scope.ServiceProvider.GetRequiredService<IGameListQuery>());
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddGameListQuery(fixture.SampleConfiguration));
}
