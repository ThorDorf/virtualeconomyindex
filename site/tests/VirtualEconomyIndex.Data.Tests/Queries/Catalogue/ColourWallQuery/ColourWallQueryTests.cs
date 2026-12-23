using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue.ColourWallQuery;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ColourWallQueryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    public async Task InitializeAsync() => await fixture.ResetAsync();

    public async Task DisposeAsync() => await fixture.ResetAsync();

    [Fact]
    public async Task Only_items_with_a_colour_of_their_own_are_on_the_wall()
    {
        string categoryPath;
        await using (var context = fixture.CreateContext())
        {
            var items = context.Set<Item>().Where(item => item.Slug == "ak-47-redline");
            categoryPath = await items.Select(item => item.Category!.Path).SingleAsync();
            var attributes = GameAttributeSerializer.Serialize(new FinalFantasy14Item(1, 1, false, "#1e1e1e", true));
            await items.ExecuteUpdateAsync(update => update.SetProperty(item => item.AttributesJson, attributes));
        }

        var wall = Assert.Single(await GetAsync("cs2", categoryPath));

        Assert.Equal("/cs2/items/ak-47-redline/", wall.PagePath);
        Assert.Equal(new ItemColourAttributes("#1e1e1e", true), wall.Colour);
        Assert.True(wall.Price > 0m);
        Assert.Empty(await GetAsync("cs2", "unknown"));
        Assert.Empty(await GetAsync("unknown", categoryPath));
    }

    private async Task<IReadOnlyList<ColourWallItemReadModel>> GetAsync(string gameSlug, string categoryPath)
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddColourWallQuery(fixture.SampleConfiguration));
        return await provider.GetRequiredService<IColourWallQuery>().GetAsync(gameSlug, categoryPath, CancellationToken.None);
    }
}
