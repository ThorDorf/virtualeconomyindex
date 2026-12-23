using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue.HeroOutfitQuery;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class HeroOutfitQueryTests(DatabaseFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => fixture.ResetAsync();

    public async Task DisposeAsync() => await fixture.ResetAsync();

    [Fact]
    public async Task A_set_is_returned_only_when_every_part_has_an_offer()
    {
        List<Item> items;
        await using (var context = fixture.CreateContext())
        {
            items = await (
                    from item in context.Set<Item>()
                    join price in context.Set<ReferencePrice>() on item.DefaultVariantIdentifier equals (int?)price.VariantIdentifier
                    join page in context.Set<PageIndexState>() on item.Identifier equals page.EntityIdentifier
                    where item.Game!.Slug == "cs2" && price.LowestPrice > 0 && price.LowestMarketplaceIdentifier != null
                        && page.PageType == PageType.Item && page.State != IndexState.Hidden
                    orderby item.Identifier
                    select new Item { Identifier = item.Identifier, Name = item.Name })
                .Take(3)
                .ToListAsync();
            var identifiers = items.Select(item => item.Identifier).ToList();
            await context.Set<Item>().Where(item => identifiers.Contains(item.Identifier)).ExecuteUpdateAsync(update => update.SetProperty(item => item.ImageSourceUrl, "picture"));
        }

        await SetAttributesAsync(items[0], new SteamGameItem("Wearable", "Sand King", items[2].Name, [items[0].Name, items[1].Name]));
        await SetAttributesAsync(items[1], new SteamGameItem("Wearable", "Lifestealer", "Unfinished", [items[1].Name, "Not on sale"]));

        var outfit = Assert.Single(await GetAsync("cs2", 2));

        Assert.Equal(("Sand King", items[2].Name), (outfit.Hero, outfit.SetName));
        Assert.Equal([items[0].Name, items[1].Name], outfit.Parts.Select(part => part.Name));
        Assert.Equal(outfit.Parts[0].LowestPrice + outfit.Parts[1].LowestPrice, outfit.TotalPrice);
        Assert.Equal(items[2].Name, outfit.WholeSet?.Name);
        Assert.All(outfit.Parts, part => Assert.NotEmpty(part.MarketplaceName));
        Assert.Empty(await GetAsync("cs2", 3));
        Assert.Empty(await GetAsync("cs2", 2, outfit.TotalPrice / outfit.WholeSet!.LowestPrice / 2m));
        Assert.Empty(await GetAsync("unknown-game", 2));
    }

    private async Task SetAttributesAsync(Item item, SteamGameItem attributes)
    {
        var json = GameAttributeSerializer.Serialize(attributes);
        await using var context = fixture.CreateContext();
        await context.Set<Item>().Where(candidate => candidate.Identifier == item.Identifier).ExecuteUpdateAsync(update => update.SetProperty(candidate => candidate.AttributesJson, json));
    }

    private async Task<IReadOnlyList<HeroOutfitReadModel>> GetAsync(string gameSlug, int minimumParts, decimal maximumTotalToWholeSet = 100_000m)
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddHeroOutfitQuery(fixture.SampleConfiguration));
        return await provider.GetRequiredService<IHeroOutfitQuery>().GetAsync(gameSlug, minimumParts, maximumTotalToWholeSet, CancellationToken.None);
    }
}
