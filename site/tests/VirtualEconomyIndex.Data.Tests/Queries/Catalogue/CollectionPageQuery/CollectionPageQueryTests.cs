using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class CollectionPageQueryTests
{
    private const string GameSlug = "cs2";
    private const string KilowattSlug = "the-kilowatt-collection";

    private readonly DatabaseFixture fixture;

    public CollectionPageQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task KilowattCollectionHasItsFieldsAndItemsGroupedByRarity()
    {
        var page = await GetAsync(GameSlug, KilowattSlug);

        Assert.NotNull(page);
        Assert.Equal(GameSlug, page.Game.Slug);
        Assert.Equal("The Kilowatt Collection", page.Collection.Name);
        Assert.Equal(KilowattSlug, page.Collection.Slug);
        Assert.Equal(new DateOnly(2025, 2, 6), page.Collection.ReleasedOn);
        Assert.Equal(IndexState.Indexable, page.IndexState);

        Assert.NotEmpty(page.Tiers);
        Assert.Equal(page.Tiers.Count, page.Tiers.Select(tier => tier.RarityKey).Distinct().Count());
        Assert.All(page.Tiers, tier => Assert.NotEmpty(tier.Items));
        var items = page.Tiers.SelectMany(tier => tier.Items).ToList();
        Assert.Equal(6, page.ItemCount);
        Assert.Equal(page.ItemCount, items.Count);
        Assert.Equal(items.Select(item => item.Name).Order(StringComparer.Ordinal), items.Select(item => item.Name).Distinct().Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task TiersAreOrderedByRaritySortOrderDescending()
    {
        var page = await GetAsync(GameSlug, KilowattSlug);

        Assert.NotNull(page);
        await using var context = fixture.CreateContext();
        var sortOrders = page.Tiers
            .Select(tier => context.Set<VirtualEconomyIndex.Domain.Catalogue.Rarity>().Single(rarity => rarity.RarityKey == tier.RarityKey).SortOrder)
            .ToList();
        Assert.Equal(sortOrders.OrderByDescending(order => order), sortOrders);
    }

    [Fact]
    public async Task TotalValueEqualsTheSumOfTheItemPrices()
    {
        var page = await GetAsync(GameSlug, KilowattSlug);

        Assert.NotNull(page);
        var prices = page.Tiers.SelectMany(tier => tier.Items).Where(item => item.ReferencePrice is not null).Select(item => item.ReferencePrice!.Amount).ToList();
        Assert.NotEmpty(prices);
        Assert.Equal(prices.Sum(), page.TotalValue);
        Assert.NotNull(page.CheapestItem);
        Assert.NotNull(page.MostExpensiveItem);
        Assert.Equal(prices.Min(), page.CheapestItem.Price.Amount);
        Assert.Equal(prices.Max(), page.MostExpensiveItem.Price.Amount);
        Assert.Equal("USD", page.CheapestItem.Price.CurrencyCode);
        Assert.Null(page.CheapestItem.Price.MarketplaceSlug);
        Assert.Equal(DateTimeKind.Utc, page.CheapestItem.Price.ObservedAtUtc.Kind);
    }

    [Fact]
    public async Task ItemsCarryTheirFloatRangeChangeAndQuantity()
    {
        var page = await GetAsync(GameSlug, KilowattSlug);

        Assert.NotNull(page);
        var items = page.Tiers.SelectMany(tier => tier.Items).ToList();
        Assert.All(items, item => Assert.False(string.IsNullOrEmpty(item.AttributesJson)));
        Assert.Contains(items, item => item.TotalQuantity > 0);
    }

    [Fact]
    public async Task KilowattCaseIsAmongTheContainers()
    {
        var page = await GetAsync(GameSlug, KilowattSlug);

        Assert.NotNull(page);
        Assert.Contains(page.Containers, container => container.Slug == "kilowatt-case");
    }

    [Theory]
    [InlineData(GameSlug, "no-such-collection")]
    [InlineData("no-such-game", KilowattSlug)]
    public async Task UnknownSlugReturnsNull(string gameSlug, string collectionSlug)
    {
        var page = await GetAsync(gameSlug, collectionSlug);

        Assert.Null(page);
    }

    [Fact]
    public async Task UncachedReadStaysWithinFiveStatementsAndCachedReadRunsNone()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ICollectionPageQuery>();

        fixture.StatementCounter.Reset();
        var page = await query.GetAsync(GameSlug, KilowattSlug, CancellationToken.None);
        var uncachedCount = fixture.StatementCounter.Count;

        fixture.StatementCounter.Reset();
        var cachedPage = await query.GetAsync(GameSlug, KilowattSlug, CancellationToken.None);

        Assert.NotNull(page);
        Assert.InRange(uncachedCount, 1, 5);
        Assert.NotNull(cachedPage);
        Assert.Equal(page.Collection, cachedPage.Collection);
        Assert.Equal(0, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task ItemsAreReadByThePrimaryKey()
    {
        await using var context = fixture.CreateContext();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT item_identifier FROM collection_items WHERE collection_identifier = 1",
            "collection_items",
            "PRIMARY");
    }

    [Fact]
    public async Task QueryResolvesAfterRegistration()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();

        Assert.IsType<CollectionPageQuery>(scope.ServiceProvider.GetRequiredService<ICollectionPageQuery>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>());
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddCollectionPageQuery(fixture.SampleConfiguration));

    private async Task<CollectionPageReadModel?> GetAsync(string gameSlug, string collectionSlug)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<ICollectionPageQuery>().GetAsync(gameSlug, collectionSlug, CancellationToken.None);
    }
}
