using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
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

    [Fact]
    public async Task TwoDozenLongSetNamesAreStillCached()
    {
        await using var context = fixture.CreateContext();
        var path = await context.Set<Item>()
            .Where(item => item.Game!.Slug == "cs2" && context.Set<ReferencePrice>().Any(price => price.VariantIdentifier == item.DefaultVariantIdentifier && price.Price != null))
            .Join(context.Set<ItemCategory>(), item => item.CategoryIdentifier, category => category.Identifier, (_, category) => category.Path)
            .FirstAsync();
        string[] paths = [path, .. Enumerable.Range(1, 24).Select(number => $"a-set-with-a-very-long-name-that-goes-on-and-on-{number}")];
        await using var provider = fixture.CreateServiceProvider(services => new CategoryHighlightsQueryModule().Register(services, fixture.SampleConfiguration, null!));
        var query = provider.GetRequiredService<ICategoryHighlightsQuery>();
        try
        {
            var first = (await query.GetAsync("cs2", paths, 1, CancellationToken.None))[path];
            await context.Set<Item>().ExecuteUpdateAsync(setters => setters.SetProperty(item => item.Name, "Renamed"));

            Assert.Equal(first, (await query.GetAsync("cs2", paths, 1, CancellationToken.None))[path]);
        }
        finally
        {
            await fixture.ResetAsync();
        }
    }

    private async Task<IReadOnlyDictionary<string, IReadOnlyList<CategoryHighlightReadModel>>> GetAsync(string gameSlug, IReadOnlyList<string> paths, int itemsPerCategory)
    {
        await using var provider = fixture.CreateServiceProvider(services => new CategoryHighlightsQueryModule().Register(services, fixture.SampleConfiguration, null!));
        return await provider.GetRequiredService<ICategoryHighlightsQuery>().GetAsync(gameSlug, paths, itemsPerCategory, CancellationToken.None);
    }
}
