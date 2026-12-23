using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue.ItemKindQuery;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ItemKindQueryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string RedlinePath = "/cs2/items/ak-47-redline/";

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        await using var context = fixture.CreateContext();
        await context.Set<Item>()
            .Where(item => item.Slug == "ak-47-redline")
            .ExecuteUpdateAsync(update => update
                .SetProperty(item => item.AttributesJson, GameAttributeSerializer.Serialize(new SteamGameItem("Rifle")))
                .SetProperty(item => item.ImageSourceUrl, "picture"));
    }

    public async Task DisposeAsync() => await fixture.ResetAsync();

    [Fact]
    public async Task Only_items_of_the_kinds_with_a_served_page_are_returned()
    {
        var item = Assert.Single(await GetAsync("cs2", "Rifle", "Boots"));
        Assert.Equal((RedlinePath, "Rifle", "picture"), (item.PagePath, item.Kind, item.ImageSourceUrl));
        Assert.True(item.Price > 0m && item.ListedValue > 0m);

        Assert.Empty(await GetAsync("cs2", "Boots"));
        Assert.Empty(await GetAsync("unknown-game", "Rifle"));

        await using (var context = fixture.CreateContext())
        {
            await context.Set<PageIndexState>()
                .Where(state => state.UrlPath == RedlinePath)
                .ExecuteUpdateAsync(update => update.SetProperty(state => state.State, IndexState.Hidden));
        }

        Assert.Empty(await GetAsync("cs2", "Rifle"));
    }

    private async Task<IReadOnlyList<ItemKindReadModel>> GetAsync(string gameSlug, params string[] kinds)
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddItemKindQuery(fixture.SampleConfiguration));
        return await provider.GetRequiredService<IItemKindQuery>().GetAsync(gameSlug, kinds, CancellationToken.None);
    }
}
