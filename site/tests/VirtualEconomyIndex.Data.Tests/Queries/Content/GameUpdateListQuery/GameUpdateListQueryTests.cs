using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Content;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Content.GameUpdateListQuery;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class GameUpdateListQueryTests : IClassFixture<GameUpdateListQueryDatabaseReset>
{
    private const string GameSlug = "cs2";
    private const string KilowattSlug = "kilowatt-case-release";
    private const string KilowattUrlPath = "/cs2/updates/kilowatt-case-release/";
    private const string TournamentSlug = "sample-tournament-2027";
    private const string IgnoredSlug = "sample-ignored-event-2027";
    private const int UncachedStatementBudget = 3;
    private const int TournamentDaysAhead = 5;

    private readonly DatabaseFixture fixture;

    public GameUpdateListQueryTests(DatabaseFixture fixture, GameUpdateListQueryDatabaseReset databaseReset)
    {
        this.fixture = fixture;
        databaseReset.Fixture = fixture;
    }

    [Fact]
    public async Task PublishedHoldsTheSampleUpdateWithItsContentPagePath()
    {
        var list = await GetAsync(GameSlug, 5);

        Assert.NotNull(list);
        Assert.Equal(GameSlug, list.Game.Slug);

        var update = Assert.Single(list.Published);
        Assert.Equal(KilowattSlug, update.Slug);
        Assert.Equal(KilowattUrlPath, update.UrlPath);
        Assert.Equal(GameUpdateType.ContainerRelease, update.UpdateType);
        Assert.False(update.IsEventModeActive);
    }

    [Fact]
    public async Task LimitOfOneReturnsAtMostOnePublishedUpdate()
    {
        var list = await GetAsync(GameSlug, 1);

        Assert.NotNull(list);
        Assert.Single(list.Published);
    }

    [Fact]
    public async Task LimitBelowOneThrows()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IGameUpdateListQuery>();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => query.GetAsync(GameSlug, 0, CancellationToken.None));
    }

    [Fact]
    public async Task LimitAboveFiftyThrows()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IGameUpdateListQuery>();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => query.GetAsync(GameSlug, 51, CancellationToken.None));
    }

    [Fact]
    public async Task UnknownGameReturnsNull()
    {
        Assert.Null(await GetAsync("no-such-game", 5));
    }

    [Fact]
    public async Task FutureEventAppearsUnderUpcomingOnlyAndIgnoredEventsAreLeftOut()
    {
        await AddEventsAsync();

        var list = await GetAsync(GameSlug, 5);

        Assert.NotNull(list);
        var upcoming = Assert.Single(list.Upcoming);
        Assert.Equal(TournamentSlug, upcoming.Slug);
        Assert.Equal(GameUpdateType.Tournament, upcoming.UpdateType);
        Assert.Equal(DatabaseFixture.SampleNowUtc.AddDays(TournamentDaysAhead), upcoming.PublishedAtUtc);
        Assert.DoesNotContain(list.Published, update => update.Slug == TournamentSlug);
        Assert.DoesNotContain(list.Upcoming, update => update.Slug == IgnoredSlug);
    }

    [Fact]
    public async Task UncachedReadStaysWithinBudgetAndCachedReadRunsNone()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IGameUpdateListQuery>();

        fixture.StatementCounter.Reset();
        var list = await query.GetAsync(GameSlug, 5, CancellationToken.None);
        var uncachedCount = fixture.StatementCounter.Count;

        fixture.StatementCounter.Reset();
        var cached = await query.GetAsync(GameSlug, 5, CancellationToken.None);

        Assert.NotNull(list);
        Assert.NotNull(cached);
        Assert.InRange(uncachedCount, 1, UncachedStatementBudget);
        Assert.Equal(list.Published.Count, cached.Published.Count);
        Assert.Equal(0, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task PublishedByGameUsesTheGameAndPublishedIndex()
    {
        await using var context = fixture.CreateContext();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT * FROM game_updates WHERE game_identifier = 1 ORDER BY published_at_utc DESC LIMIT 5",
            "game_updates",
            "ix_game_updates_game_identifier_published_at_utc");
    }

    [Fact]
    public async Task QueryResolvesAfterRegistration()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IGameUpdateListQuery>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>());
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddGameUpdateListQuery(fixture.SampleConfiguration));

    private async Task<GameUpdateListReadModel?> GetAsync(string gameSlug, int limit)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IGameUpdateListQuery>().GetAsync(gameSlug, limit, CancellationToken.None);
    }

    private async Task AddEventsAsync()
    {
        await using var context = fixture.CreateContext();
        var game = context.Set<Game>().Single(candidate => candidate.Slug == GameSlug);

        context.Set<GameUpdate>().AddRange(
            CreateEvent(game.Identifier, TournamentSlug, GameUpdateType.Tournament, GameUpdateStatus.Published, DatabaseFixture.SampleNowUtc.AddDays(TournamentDaysAhead)),
            CreateEvent(game.Identifier, IgnoredSlug, GameUpdateType.Sale, GameUpdateStatus.Ignored, DatabaseFixture.SampleNowUtc.AddDays(6)));
        await context.SaveChangesAsync();
    }

    private static GameUpdate CreateEvent(short gameIdentifier, string slug, GameUpdateType updateType, GameUpdateStatus status, DateTime publishedAtUtc) =>
        new()
        {
            CreatedAtUtc = DatabaseFixture.SampleNowUtc,
            GameIdentifier = gameIdentifier,
            UpdateType = updateType,
            SourceName = GameUpdateSourceName.Manual,
            SourceKey = slug,
            Title = slug,
            Slug = slug,
            PublishedAtUtc = publishedAtUtc,
            DetectedAtUtc = DatabaseFixture.SampleNowUtc,
            Status = status,
        };
}
