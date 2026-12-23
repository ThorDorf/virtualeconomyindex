using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ItemListQueryTests
{
    private const string GameSlug = "cs2";
    private const string RedlineSlug = "ak-47-redline";
    private const int DefaultPageSize = 50;

    private static readonly ItemListFilter NoFilter = new(null, null, null);

    private readonly DatabaseFixture fixture;

    public ItemListQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task WeaponListContainsRedlineWithItsReferencePriceAndThirtySparklinePoints()
    {
        var list = await GetAsync("rifles/ak-47", NoFilter, ItemListSort.MarketCapitalisationDescending, new PagedRequest(1, DefaultPageSize));

        Assert.NotNull(list);
        var redline = Assert.Single(list.Items, item => item.Slug == RedlineSlug);
        Assert.Equal("AK-47 | Redline", redline.Name);
        Assert.Equal("Classified", redline.RarityName);
        Assert.NotNull(redline.ReferencePrice);
        Assert.Equal(31.65m, redline.ReferencePrice.Amount);
        Assert.Equal("USD", redline.ReferencePrice.CurrencyCode);
        Assert.Null(redline.ReferencePrice.MarketplaceName);
        Assert.Equal(DateTimeKind.Utc, redline.ReferencePrice.ObservedAtUtc.Kind);
        Assert.Equal(0.7962m, redline.ChangePercent24Hours);
        Assert.Equal(5.1495m, redline.ChangePercent7Days);
        Assert.Equal(-4.0909m, redline.ChangePercent30Days);
        Assert.Equal(4, redline.MarketplaceCount);
        Assert.Equal(165, redline.TotalQuantity);
        Assert.Equal(5741.45m, redline.ListedValue);
        Assert.Equal(30, redline.Sparkline.Count);
        Assert.Equal(redline.Sparkline.OrderBy(point => point.Date).ToList(), redline.Sparkline);
        Assert.Equal(new DateOnly(2027, 1, 1), redline.Sparkline[^1].Date);
        Assert.Equal(list.Items.Count, list.TotalCount);
        Assert.Equal("rifles/ak-47", list.Category?.Path);
        Assert.Equal("AK-47", list.Category?.Name);
        Assert.Equal(GameSlug, list.Game.Slug);
        Assert.Equal([$"/{GameSlug}/", $"/{GameSlug}/rifles/", $"/{GameSlug}/rifles/ak-47/"], list.Breadcrumb.Select(entry => entry.Path));
    }

    [Fact]
    public async Task ParentCategoryContainsTheItemsOfItsChildren()
    {
        var list = await GetAsync("rifles", NoFilter, ItemListSort.NameAscending, new PagedRequest(1, DefaultPageSize));

        Assert.NotNull(list);
        Assert.Contains(list.Items, item => item.Slug == RedlineSlug);
        Assert.DoesNotContain(list.Items, item => item.Slug.StartsWith("glock-18", StringComparison.Ordinal));
        Assert.Equal(list.Items.Count, list.TotalCount);
        Assert.Equal([$"/{GameSlug}/", $"/{GameSlug}/rifles/"], list.Breadcrumb.Select(entry => entry.Path));
    }

    [Fact]
    public async Task NullCategoryListsTheWholeGame()
    {
        var list = await GetAsync(null, NoFilter, ItemListSort.NameAscending, new PagedRequest(1, DefaultPageSize));
        var rifles = await GetAsync("rifles", NoFilter, ItemListSort.NameAscending, new PagedRequest(1, DefaultPageSize));

        Assert.NotNull(list);
        Assert.NotNull(rifles);
        Assert.Null(list.Category);
        Assert.Equal([$"/{GameSlug}/"], list.Breadcrumb.Select(entry => entry.Path));
        Assert.True(list.TotalCount > rifles.TotalCount);
        Assert.Contains(list.Items, item => item.Slug == RedlineSlug);
    }

    [Fact]
    public async Task PriceFilterKeepsRedlineBetween31And32AndEmptiesBetween100And200()
    {
        var kept = await GetAsync("rifles/ak-47", new ItemListFilter(null, 31m, 32m), ItemListSort.PriceAscending, new PagedRequest(1, DefaultPageSize));
        var empty = await GetAsync("rifles/ak-47", new ItemListFilter("Classified", 100m, 200m), ItemListSort.PriceAscending, new PagedRequest(1, DefaultPageSize));

        Assert.NotNull(kept);
        Assert.Contains(kept.Items, item => item.Slug == RedlineSlug);
        Assert.All(kept.Items, item => Assert.InRange(item.ReferencePrice!.Amount, 31m, 32m));
        Assert.NotNull(empty);
        Assert.Equal(0, empty.TotalCount);
        Assert.Empty(empty.Items);
    }

    [Fact]
    public async Task RarityFilterKeepsOnlyThatRarity()
    {
        var list = await GetAsync("rifles/ak-47", new ItemListFilter("Classified", null, null), ItemListSort.NameAscending, new PagedRequest(1, DefaultPageSize));

        Assert.NotNull(list);
        Assert.Contains(list.Items, item => item.Slug == RedlineSlug);
        Assert.All(list.Items, item => Assert.Equal("Classified", item.RarityName));
    }

    [Fact]
    public async Task NameFiltersReadOnePartOfTheNameWithoutRegardToCase()
    {
        var foil = await GetStickersAsync(NoFilter with { NameFinish = "foil" });
        var crown = await GetStickersAsync(NoFilter with { NameSubject = "Crown", NameFinish = "Foil" });
        var ending = await GetStickersAsync(NoFilter with { NameEnding = "Howling Dawn" });
        var partOfAnEnding = await GetStickersAsync(NoFilter with { NameEnding = "Dawn" });

        Assert.Equal(["Sticker | Crown (Foil)", "Sticker | Flammable (Foil)"], foil);
        Assert.Equal(["Sticker | Crown (Foil)"], crown);
        Assert.Equal(["Sticker | Howling Dawn"], ending);
        Assert.Empty(partOfAnEnding);

        async Task<IReadOnlyList<string>> GetStickersAsync(ItemListFilter filter) =>
            (await GetAsync("stickers", filter, ItemListSort.NameAscending, new PagedRequest(1, DefaultPageSize)))!.Items.Select(item => item.Name).ToList();
    }

    [Fact]
    public async Task PriceAscendingIsAscendingAndPriceDescendingIsDescending()
    {
        var ascending = await GetAsync("rifles", NoFilter, ItemListSort.PriceAscending, new PagedRequest(1, DefaultPageSize));
        var descending = await GetAsync("rifles", NoFilter, ItemListSort.PriceDescending, new PagedRequest(1, DefaultPageSize));

        Assert.NotNull(ascending);
        Assert.NotNull(descending);
        var ascendingPrices = ascending.Items.Select(item => item.ReferencePrice!.Amount).ToList();
        var descendingPrices = descending.Items.Select(item => item.ReferencePrice!.Amount).ToList();
        Assert.True(ascendingPrices.Count > 1);
        Assert.Equal(ascendingPrices.Order().ToList(), ascendingPrices);
        Assert.Equal(descendingPrices.OrderDescending().ToList(), descendingPrices);
    }

    [Fact]
    public async Task MarketCapitalisationIsTheDefaultOrderAndNameAscendingIsAlphabetical()
    {
        var byCapitalisation = await GetAsync("rifles", NoFilter, default, new PagedRequest(1, DefaultPageSize));
        var byName = await GetAsync("rifles", NoFilter, ItemListSort.NameAscending, new PagedRequest(1, DefaultPageSize));

        Assert.NotNull(byCapitalisation);
        Assert.NotNull(byName);
        var values = byCapitalisation.Items.Select(item => item.ListedValue).ToList();
        Assert.Equal(values.OrderDescending().ToList(), values);
        var names = byName.Items.Select(item => item.Name).ToList();
        Assert.Equal(names.Order(StringComparer.Ordinal).ToList(), names.ToList());
    }

    [Fact]
    public async Task Change7DaysDescendingPutsTheBiggestRiseFirst()
    {
        var list = await GetAsync("rifles", NoFilter, ItemListSort.Change7DaysDescending, new PagedRequest(1, DefaultPageSize));

        Assert.NotNull(list);
        var changes = list.Items.Where(item => item.ChangePercent7Days.HasValue).Select(item => item.ChangePercent7Days!.Value).ToList();
        Assert.True(changes.Count > 1);
        Assert.Equal(changes.OrderDescending().ToList(), changes);
    }

    [Fact]
    public async Task OnlyWeeklyGainersKeepsTheItemsOfTheCalculatedList()
    {
        var all = await GetAsync(null, NoFilter with { OnlyWeeklyGainers = false }, ItemListSort.Change7DaysDescending, new PagedRequest(1, DefaultPageSize));
        var gainers = await GetAsync(null, NoFilter with { OnlyWeeklyGainers = true }, ItemListSort.Change7DaysDescending, new PagedRequest(1, DefaultPageSize));

        Assert.NotNull(all);
        Assert.NotNull(gainers);
        Assert.InRange(gainers.TotalCount, 1, all.TotalCount - 1);
        Assert.All(gainers.Items, item => Assert.True(item.ChangePercent7Days > 0m));
    }

    [Fact]
    public async Task PricedBetweenKeepsTheItemsThatCouldBeBoughtInThoseDays()
    {
        var today = DateOnly.FromDateTime(DatabaseFixture.SampleNowUtc);
        var list = await GetAsync("rifles", NoFilter with { PricedBetween = (today.AddDays(-30), today.AddDays(-2)) }, ItemListSort.MarketCapitalisationDescending, new PagedRequest(1, DefaultPageSize));
        var before = await GetAsync("rifles", NoFilter with { PricedBetween = (today.AddYears(-20), today.AddYears(-19)) }, ItemListSort.MarketCapitalisationDescending, new PagedRequest(1, DefaultPageSize));

        Assert.NotEmpty(list!.Items);
        Assert.All(list.Items, item => Assert.NotNull(item.ReferencePrice));
        Assert.Empty(before!.Items);
    }

    [Fact]
    public async Task SecondPageOfFiveDoesNotRepeatTheFirstPage()
    {
        var first = await GetAsync("rifles", NoFilter, ItemListSort.PriceAscending, new PagedRequest(1, 5));
        var second = await GetAsync("rifles", NoFilter, ItemListSort.PriceAscending, new PagedRequest(2, 5));

        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.Equal(5, first.Items.Count);
        Assert.NotEmpty(second.Items);
        Assert.Equal(first.TotalCount, second.TotalCount);
        Assert.Empty(first.Items.Select(item => item.Slug).Intersect(second.Items.Select(item => item.Slug)));
    }

    [Fact]
    public async Task PageBeyondTheEndIsEmptyButKeepsTheTotal()
    {
        var list = await GetAsync("rifles/ak-47", NoFilter, ItemListSort.NameAscending, new PagedRequest(9, 5));

        Assert.NotNull(list);
        Assert.Empty(list.Items);
        Assert.True(list.TotalCount > 0);
    }

    [Fact]
    public async Task ItemWithoutAPriceSortsLastAndHasNoSparkline()
    {
        var list = await GetAsync("charms", NoFilter, ItemListSort.PriceAscending, new PagedRequest(1, DefaultPageSize));

        Assert.NotNull(list);
        Assert.NotEmpty(list.Items);
        Assert.All(list.Items, item =>
        {
            Assert.Null(item.ReferencePrice);
            Assert.Empty(item.Sparkline);
            Assert.Equal(0, item.MarketplaceCount);
        });
    }

    [Fact]
    public async Task UnknownCategoryAndUnknownGameReturnNull()
    {
        Assert.Null(await GetAsync("rifles/no-such-weapon", NoFilter, ItemListSort.NameAscending, new PagedRequest(1, 5)));
        Assert.Null(await GetAsync("no-such-category", NoFilter, ItemListSort.NameAscending, new PagedRequest(1, 5)));
        Assert.Null(await GetAsync(null, NoFilter, ItemListSort.NameAscending, new PagedRequest(1, 5), "no-such-game"));
    }

    [Fact]
    public async Task UncachedReadStaysWithinFiveStatementsAndCachedReadRunsNone()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IItemListQuery>();
        var request = new PagedRequest(1, DefaultPageSize);

        fixture.StatementCounter.Reset();
        var list = await query.GetAsync(GameSlug, "rifles", NoFilter, ItemListSort.MarketCapitalisationDescending, request, CancellationToken.None);
        var uncachedCount = fixture.StatementCounter.Count;

        fixture.StatementCounter.Reset();
        var cached = await query.GetAsync(GameSlug, "rifles", NoFilter, ItemListSort.MarketCapitalisationDescending, request, CancellationToken.None);

        Assert.NotNull(list);
        Assert.NotNull(cached);
        Assert.InRange(uncachedCount, 1, 5);
        Assert.Equal(5, uncachedCount);
        Assert.Equal(list.TotalCount, cached.TotalCount);
        Assert.Equal(0, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task WholeGameReadStaysWithinFourStatements()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IItemListQuery>();

        fixture.StatementCounter.Reset();
        var list = await query.GetAsync(GameSlug, null, NoFilter, ItemListSort.NameAscending, new PagedRequest(1, DefaultPageSize), CancellationToken.None);

        Assert.NotNull(list);
        Assert.Equal(4, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task CategoryItemsCanUseTheCategoryIndex()
    {
        await using var context = fixture.CreateContext();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT identifier FROM items WHERE category_identifier IN (1, 2)",
            "items",
            "ix_items_category_identifier");
    }

    [Fact]
    public async Task QueryResolvesAfterRegistration()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();

        Assert.IsType<ItemListQuery>(scope.ServiceProvider.GetRequiredService<IItemListQuery>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>());
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddItemListQuery(fixture.SampleConfiguration));

    [Fact]
    public async Task OnlyTheDearestItemOfEveryCategoryIsTakenWithinThePriceLimits()
    {
        var all = await GetAsync(null, new ItemListFilter(null, 1m, 100m), ItemListSort.PriceDescending, new PagedRequest(1, 200));
        var list = await GetAsync(null, new ItemListFilter(null, 1m, 100m) { OnlyDearestOfCategory = true, IsFixed = true }, ItemListSort.CategoryOrder, new PagedRequest(1, 200));

        Assert.NotEmpty(list!.Items);
        Assert.InRange(list.Items.Count, 1, all!.Items.Count - 1);
        Assert.Contains(all.Items[0].Slug, list.Items.Select(item => item.Slug));
        Assert.All(list.Items, item => Assert.InRange(item.ReferencePrice!.Amount, 1m, 100m));
    }

    [Fact]
    public async Task Change30DaysDescendingPutsTheBiggestRiseFirst()
    {
        var list = await GetAsync(null, NoFilter, ItemListSort.Change30DaysDescending, new PagedRequest(1, 200));

        var changes = list!.Items.Where(item => item.ChangePercent30Days is not null).Select(item => item.ChangePercent30Days!.Value).ToList();
        Assert.NotEmpty(changes);
        Assert.Equal(changes.OrderDescending(), changes);
        Assert.Equal(changes, list.Items.Take(changes.Count).Select(item => item.ChangePercent30Days!.Value));
    }

    [Fact]
    public async Task SealedProductsCanBeLeftOut()
    {
        await using var context = fixture.CreateContext();
        try
        {
            await context.Set<Item>().Where(item => item.Slug == RedlineSlug).ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.AttributesJson, """{"sealedKind":"Booster Boxes","productIdentifier":1,"setIdentifier":1}"""));
            var all = await GetAsync(null, NoFilter, ItemListSort.NameAscending, new PagedRequest(1, 200));
            var list = await GetAsync(null, new ItemListFilter(null, null, null) { WithoutSealedProducts = true, IsFixed = true }, ItemListSort.NameAscending, new PagedRequest(1, 200));

            Assert.Equal(all!.TotalCount - 1, list!.TotalCount);
            Assert.DoesNotContain(list.Items, item => item.Slug == RedlineSlug);
        }
        finally
        {
            await fixture.ResetAsync();
        }
    }

    private async Task<ItemListReadModel?> GetAsync(
        string? categoryPath,
        ItemListFilter filter,
        ItemListSort sort,
        PagedRequest page,
        string gameSlug = GameSlug)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IItemListQuery>()
            .GetAsync(gameSlug, categoryPath, filter, sort, page, CancellationToken.None);
    }
}
