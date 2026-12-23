using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class CategoryHighlightsQueryTests(DatabaseFixture fixture)
{
    [Fact]
    public async Task EveryNamedCategoryGivesItsMostValuableItemsFirst()
    {
        await using var context = fixture.CreateContext();
        var paths = await context.Set<Item>()
            .Join(context.Set<ItemCategory>(), item => item.CategoryIdentifier, category => category.Identifier, (_, category) => category.Path)
            .Distinct()
            .ToListAsync();

        var highlights = await GetAsync("cs2", paths, 2);

        Assert.NotEmpty(highlights);
        Assert.All(highlights, category => Assert.Contains(category.Key, paths));
        Assert.All(highlights.Values, items =>
        {
            Assert.InRange(items.Count, 1, 2);
            Assert.Equal(items.OrderByDescending(item => item.Price), items);
        });
        var single = await GetAsync("cs2", [highlights.Keys.First()], 1);
        Assert.Equal(highlights.Values.First()[0], Assert.Single(Assert.Single(single).Value));
    }

    [Fact]
    public async Task NoCategoryAndAnotherGameGiveNothing()
    {
        Assert.Empty(await GetAsync("cs2", [], 3));
        Assert.Empty(await GetAsync("no-such-game", ["rifles"], 3));
    }

    private async Task<IReadOnlyDictionary<string, IReadOnlyList<CategoryHighlightReadModel>>> GetAsync(string gameSlug, IReadOnlyList<string> paths, int itemsPerCategory)
    {
        await using var provider = fixture.CreateServiceProvider(services => new CategoryHighlightsQueryModule().Register(services, fixture.SampleConfiguration, null!));
        return await provider.GetRequiredService<ICategoryHighlightsQuery>().GetAsync(gameSlug, paths, itemsPerCategory, CancellationToken.None);
    }
}
