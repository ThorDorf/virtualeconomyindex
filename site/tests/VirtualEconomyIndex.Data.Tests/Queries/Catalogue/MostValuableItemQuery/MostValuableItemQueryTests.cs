using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MostValuableItemQueryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await fixture.ResetAsync();

    [Fact]
    public async Task EveryTopLevelCategoryHasItsDearestItem()
    {
        var items = await GetAsync("cs2");

        Assert.NotEmpty(items);
        Assert.All(items, entry =>
        {
            Assert.Equal(entry.Key, entry.Value.CategoryPath);
            Assert.DoesNotContain('/', entry.Key);
            Assert.True(entry.Value.Price > 0m);
        });
    }

    [Fact]
    public async Task AnItemWhosePageIsHiddenGivesWayToAnother()
    {
        var before = (await GetAsync("cs2")).Values.First();
        await using (var context = fixture.CreateContext())
        {
            await context.Set<PageIndexState>()
                .Where(state => state.PageType == PageType.Item
                    && context.Set<Domain.Catalogue.Item>().Any(item => item.Identifier == state.EntityIdentifier && item.Name == before.Name))
                .ExecuteUpdateAsync(setters => setters.SetProperty(state => state.State, IndexState.Hidden));
        }

        var after = await GetAsync("cs2");

        Assert.True(!after.TryGetValue(before.CategoryPath, out var next) || (next.Name != before.Name && next.Price <= before.Price));
    }

    [Fact]
    public async Task AnUnknownGameHasNone() => Assert.Empty(await GetAsync("no-such-game"));

    private async Task<IReadOnlyDictionary<string, MostValuableItemReadModel>> GetAsync(string gameSlug)
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddMostValuableItemQuery(fixture.SampleConfiguration));
        return await provider.GetRequiredService<IMostValuableItemQuery>().GetAsync(gameSlug, CancellationToken.None);
    }
}
