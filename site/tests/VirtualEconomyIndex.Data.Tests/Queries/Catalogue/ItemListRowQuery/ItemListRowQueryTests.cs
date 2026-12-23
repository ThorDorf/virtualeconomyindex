using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ItemListRowQueryTests(DatabaseFixture fixture)
{
    private const string GameSlug = "cs2";
    private const string RedlineSlug = "ak-47-redline";
    private const string RedlineName = "AK-47 | Redline";
    private static readonly string[] Wears = ["factory-new", "field-tested", "battle-scarred"];
    private static readonly ItemListFilter NoFilter = new(null, null, null);

    /// <summary>The page shows only choices these rules find something for, so they must agree with the SQL of the list.</summary>
    [Fact]
    public async Task EveryFilterFindsTheSameItemsAsTheListItself()
    {
        ItemListFilter[] filters =
        [
            NoFilter,
            new("Classified", null, null),
            new(null, 5m, 40m),
            NoFilter with { VariantSlug = "field-tested" },
            NoFilter with { VariantSlug = "factory-new", MinimumPrice = 20m },
            NoFilter with { NameFinish = "foil" },
            NoFilter with { NameSubject = "Crown", NameFinish = "Foil" },
            NoFilter with { NameEnding = "Howling Dawn" },
        ];
        await using var provider = CreateProvider();
        var list = provider.GetRequiredService<IItemListQuery>();
        var rows = provider.GetRequiredService<IItemListRowQuery>();

        foreach (var categoryPath in new[] { "rifles", "stickers" })
        {
            var all = await rows.GetAsync(GameSlug, categoryPath, Wears, CancellationToken.None);
            foreach (var filter in filters)
            {
                var listed = await list.GetAsync(GameSlug, categoryPath, filter, ItemListSort.NameAscending, new PagedRequest(1, 200), CancellationToken.None);
                var matching = all.Where(row => row.Matches(filter)).ToDictionary(row => row.Name, row => row.PriceUnder(filter));

                Assert.Equal(listed!.Items.ToDictionary(item => item.Name, item => item.ReferencePrice?.Amount), matching);
            }
        }
    }

    [Fact]
    public async Task TheRowsHoldTheRarityTheCategoryAndThePriceOfEveryWear()
    {
        await using var provider = CreateProvider();
        var rows = await provider.GetRequiredService<IItemListRowQuery>().GetAsync(GameSlug, "rifles/ak-47", Wears, CancellationToken.None);

        var redline = Assert.Single(rows, row => row.Name == RedlineName);
        Assert.Equal(("rifles/ak-47", "AK-47", "Classified"), (redline.CategoryPath, redline.CategoryName, redline.Rarity?.Name));
        Assert.Equal(redline.Price, redline.VariantPrices["field-tested"]);
        Assert.All(rows, row => Assert.StartsWith("rifles/ak-47", row.CategoryPath, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ATradingCardHasTheRarityItsSourcePrints()
    {
        await using var context = fixture.CreateContext();
        try
        {
            await context.Set<Game>().Where(game => game.Slug == GameSlug).ExecuteUpdateAsync(setters => setters
                .SetProperty(game => game.EconomyType, EconomyType.TradingCards));
            await context.Set<Item>().Where(item => item.Slug == RedlineSlug).ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.RarityIdentifier, (short?)null)
                .SetProperty(item => item.AttributesJson, """{"setName":"Base","rarity":"Secret Rare"}"""));
            await using var provider = CreateProvider();

            var rows = await provider.GetRequiredService<IItemListRowQuery>().GetAsync(GameSlug, "rifles", [], CancellationToken.None);
            var listed = await provider.GetRequiredService<IItemListQuery>()
                .GetAsync(GameSlug, "rifles", new ItemListFilter("Secret Rare", null, null), ItemListSort.NameAscending, new PagedRequest(1, 50), CancellationToken.None);

            Assert.Equal("Secret Rare", rows.Single(row => row.Name == RedlineName).Rarity?.Key);
            Assert.Equal([RedlineName], listed!.Items.Select(item => item.Name));
        }
        finally
        {
            await fixture.ResetAsync();
        }
    }

    [Fact]
    public async Task TheGroupsAreTheTopCategoriesAndAnUnknownGameHasNone()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IItemListRowQuery>();

        var groups = await query.GetGroupsAsync(GameSlug, 24, CancellationToken.None);

        Assert.Contains(groups, group => group.CategoryPath == "rifles");
        Assert.All(groups, group => Assert.DoesNotContain('/', group.CategoryPath));
        Assert.Distinct(groups.Select(group => group.CategoryPath));
        Assert.Single(await query.GetGroupsAsync(GameSlug, 1, CancellationToken.None));
        Assert.Empty(await query.GetGroupsAsync("no-such-game", 24, CancellationToken.None));
        Assert.Empty(await query.GetAsync("no-such-game", "rifles", [], CancellationToken.None));
        Assert.Empty(await query.GetPicturesAsync([], CancellationToken.None));
    }

    private ServiceProvider CreateProvider() => fixture.CreateServiceProvider(services =>
    {
        services.AddItemListQuery(fixture.SampleConfiguration);
        services.AddItemListRowQuery(fixture.SampleConfiguration);
    });
}
