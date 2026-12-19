using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class CollectionListQueryTests
{
    private const string GameSlug = "cs2";
    private const string KilowattSlug = "the-kilowatt-collection";

    private readonly DatabaseFixture fixture;

    public CollectionListQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task ListHoldsTheTwoSampleCollectionsWithItemCountAndTotalValue()
    {
        var list = await GetAsync(GameSlug);

        Assert.NotNull(list);
        Assert.Equal(GameSlug, list.Game.Slug);
        Assert.Equal(2, list.Collections.Count);

        var kilowatt = Assert.Single(list.Collections, collection => collection.Slug == KilowattSlug);
        Assert.True(kilowatt.ItemCount > 0);
        Assert.NotNull(kilowatt.TotalValue);
        Assert.True(kilowatt.TotalValue > 0m);
    }

    [Fact]
    public async Task CollectionsAreOrderedByReleaseDateDescendingThenName()
    {
        var list = await GetAsync(GameSlug);

        Assert.NotNull(list);
        var expected = list.Collections
            .OrderByDescending(collection => collection.ReleasedOn)
            .ThenBy(collection => collection.Name, StringComparer.Ordinal)
            .Select(collection => collection.Slug)
            .ToList();
        Assert.Equal(expected, list.Collections.Select(collection => collection.Slug).ToList());
    }

    [Fact]
    public async Task UnknownGameReturnsNull()
    {
        Assert.Null(await GetAsync("no-such-game"));
    }

    [Fact]
    public async Task UncachedReadStaysWithinTwoStatementsAndCachedReadRunsNone()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ICollectionListQuery>();

        fixture.StatementCounter.Reset();
        var list = await query.GetAsync(GameSlug, CancellationToken.None);
        var uncachedCount = fixture.StatementCounter.Count;

        fixture.StatementCounter.Reset();
        var cached = await query.GetAsync(GameSlug, CancellationToken.None);

        Assert.NotNull(list);
        Assert.NotNull(cached);
        Assert.InRange(uncachedCount, 1, 2);
        Assert.Equal(list.Collections.Count, cached.Collections.Count);
        Assert.Equal(0, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task CollectionsByGameAndSlugUsesTheUniqueIndex()
    {
        await using var context = fixture.CreateContext();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT identifier FROM collections WHERE game_identifier = 1 ORDER BY slug",
            "collections",
            "uq_collections_game_identifier_slug");
    }

    [Fact]
    public async Task QueryResolvesAfterRegistration()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ICollectionListQuery>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>());
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddCollectionListQuery(fixture.SampleConfiguration));

    private async Task<CollectionListReadModel?> GetAsync(string gameSlug)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<ICollectionListQuery>().GetAsync(gameSlug, CancellationToken.None);
    }
}
