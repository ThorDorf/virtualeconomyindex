using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Content;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Content;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class UpdatePageQueryTests : IAsyncLifetime
{
    private const string GameSlug = "cs2";
    private const string UpdateSlug = "kilowatt-case-release";
    private const int StatementBudget = 6;

    private readonly DatabaseFixture fixture;

    public UpdatePageQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    public Task InitializeAsync()
    {
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await fixture.ResetAsync();
    }

    [Fact]
    public async Task PublishedUpdateReturnsItsThreeReleasedEntities()
    {
        var page = await ReadAsync(GameSlug, UpdateSlug);

        Assert.NotNull(page);
        Assert.Equal("cs2", page.Game.Slug);
        Assert.Equal(UpdateSlug, page.Update.Slug);
        Assert.Equal(GameUpdateType.ContainerRelease, page.Update.UpdateType);
        Assert.Equal(DateTimeKind.Utc, page.Update.PublishedAtUtc.Kind);

        Assert.NotNull(page.Content);
        Assert.Equal("/cs2/updates/kilowatt-case-release/", page.Content.UrlPath);

        Assert.Equal(3, page.Entities.Count);
        Assert.Equal(
            [GameUpdateEntityType.Item, GameUpdateEntityType.Container, GameUpdateEntityType.Collection],
            page.Entities.Select(entity => entity.EntityType).ToArray());

        var container = Assert.Single(page.Entities, entity => entity.EntityType == GameUpdateEntityType.Container);
        Assert.Equal("kilowatt-case", container.Slug);
        Assert.NotNull(container.CurrentReferencePrice);
        Assert.Equal(0.90m, container.CurrentReferencePrice.Amount);
        Assert.Null(container.CurrentReferencePrice.MarketplaceSlug);

        var collection = Assert.Single(page.Entities, entity => entity.EntityType == GameUpdateEntityType.Collection);
        Assert.Equal("the-kilowatt-collection", collection.Slug);
        Assert.Null(collection.ImageFileName);
        Assert.Null(collection.FirstObservedPrice);
        Assert.Null(collection.CurrentReferencePrice);
        Assert.Null(collection.ChangeSinceFirstObservedPercent);

        var item = Assert.Single(page.Entities, entity => entity.EntityType == GameUpdateEntityType.Item);
        Assert.NotNull(item.FirstObservedPrice);
        Assert.NotNull(item.FirstObservedAtUtc);
    }

    [Fact]
    public async Task IndexEffectShowsTheChangeSinceTheUpdate()
    {
        var page = await ReadAsync(GameSlug, UpdateSlug);

        Assert.NotNull(page);
        Assert.NotNull(page.IndexEffect);
        Assert.Equal("cs2-100", page.IndexEffect.IndexSlug);
        Assert.Equal(1010.00m, page.IndexEffect.ValueBefore);
        Assert.Equal(1042.37m, page.IndexEffect.CurrentValue);
        Assert.Equal(3.2050m, page.IndexEffect.ChangePercent);
    }

    [Fact]
    public async Task MoversAreAtMostFiveEachAndOrdered()
    {
        var page = await ReadAsync(GameSlug, UpdateSlug);

        Assert.NotNull(page);
        Assert.InRange(page.GainersSinceUpdate.Count, 0, 5);
        Assert.InRange(page.LosersSinceUpdate.Count, 0, 5);
        Assert.Equal(
            page.GainersSinceUpdate.OrderByDescending(mover => mover.ChangePercent).Select(mover => mover.VariantIdentifier),
            page.GainersSinceUpdate.Select(mover => mover.VariantIdentifier));
        Assert.Equal(
            page.LosersSinceUpdate.OrderBy(mover => mover.ChangePercent).Select(mover => mover.VariantIdentifier),
            page.LosersSinceUpdate.Select(mover => mover.VariantIdentifier));
        Assert.All(page.GainersSinceUpdate, mover => Assert.True(mover.ChangePercent > 0));
        Assert.All(page.LosersSinceUpdate, mover => Assert.True(mover.ChangePercent < 0));
        Assert.All(
            page.GainersSinceUpdate.Concat(page.LosersSinceUpdate),
            mover => Assert.True(mover.CurrentReferencePrice.Amount >= 1.00m));
    }

    [Fact]
    public async Task UpdateThatIsOnlyDetectedReturnsNull()
    {
        await using (var setupProvider = fixture.CreateServiceProvider(services => services.AddUpdatePageQuery(fixture.SampleConfiguration)))
        await using (var scope = setupProvider.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
            await context.Set<GameUpdate>()
                .Where(candidate => candidate.Slug == UpdateSlug)
                .ExecuteUpdateAsync(setters => setters.SetProperty(candidate => candidate.Status, GameUpdateStatus.Detected));
        }

        Assert.Null(await ReadAsync(GameSlug, UpdateSlug));
    }

    [Fact]
    public async Task UnknownUpdateOrGameReturnsNull()
    {
        Assert.Null(await ReadAsync(GameSlug, "no-such-update"));
        Assert.Null(await ReadAsync("no-such-game", UpdateSlug));
    }

    [Fact]
    public async Task EachLookupUsesAtMostTheStatementBudget()
    {
        foreach (var (gameSlug, updateSlug) in new[] { (GameSlug, UpdateSlug), (GameSlug, "no-such-update"), ("no-such-game", UpdateSlug) })
        {
            // A new provider has an empty cache, so the query really runs.
            await using var provider = fixture.CreateServiceProvider(services => services.AddUpdatePageQuery(fixture.SampleConfiguration));
            var query = provider.GetRequiredService<IUpdatePageQuery>();

            fixture.StatementCounter.Reset();
            await query.GetAsync(gameSlug, updateSlug, CancellationToken.None);

            Assert.True(
                fixture.StatementCounter.Count <= StatementBudget,
                $"{gameSlug}/{updateSlug} used {fixture.StatementCounter.Count} statements.");
        }
    }

    [Fact]
    public async Task UpdateLookupUsesTheUniqueGameAndSlugIndex()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddUpdatePageQuery(fixture.SampleConfiguration));
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT * FROM game_updates WHERE game_identifier = 1 AND slug = 'kilowatt-case-release'",
            "game_updates",
            "uq_game_updates_game_identifier_slug");
    }

    private async Task<UpdatePageReadModel?> ReadAsync(string gameSlug, string updateSlug)
    {
        // A new provider has an empty cache, so the query really runs.
        await using var provider = fixture.CreateServiceProvider(services => services.AddUpdatePageQuery(fixture.SampleConfiguration));
        var query = provider.GetRequiredService<IUpdatePageQuery>();
        return await query.GetAsync(gameSlug, updateSlug, CancellationToken.None);
    }
}
