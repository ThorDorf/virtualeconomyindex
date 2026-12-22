using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ItemPageQueryTests
{
    private const string GameSlug = "cs2";
    private const string RedlineSlug = "ak-47-redline";

    private readonly DatabaseFixture fixture;

    public ItemPageQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task RedlineHasEightVariantsAndTheDefaultVariantNumbers()
    {
        var page = await GetAsync(GameSlug, RedlineSlug);

        Assert.NotNull(page);
        Assert.Equal(8, page.Variants.Count);

        var defaultVariant = Assert.Single(page.Variants, variant => variant.Identifier == page.DefaultVariantIdentifier);
        Assert.Equal("field-tested", defaultVariant.Slug);
        Assert.NotNull(defaultVariant.ReferencePrice);
        Assert.Equal(31.65m, defaultVariant.ReferencePrice.Amount);
        Assert.Equal("USD", defaultVariant.ReferencePrice.CurrencyCode);
        Assert.Null(defaultVariant.ReferencePrice.MarketplaceName);
        Assert.Null(defaultVariant.ReferencePrice.MarketplaceSlug);
        Assert.Equal(DateTimeKind.Utc, defaultVariant.ReferencePrice.ObservedAtUtc.Kind);
        Assert.NotNull(defaultVariant.LowestPrice);
        Assert.Equal(30.85m, defaultVariant.LowestPrice.Amount);
        Assert.Equal("Waxpeer", defaultVariant.LowestPrice.MarketplaceName);
        Assert.Equal("waxpeer", defaultVariant.LowestPrice.MarketplaceSlug);
        Assert.Equal(new DateTime(2027, 1, 1, 11, 55, 0, DateTimeKind.Utc), defaultVariant.LowestPrice.ObservedAtUtc);
        Assert.Equal(4, defaultVariant.MarketplaceCount);
        Assert.Equal(4.3760m, defaultVariant.SpreadPercent);
        Assert.Equal(70, defaultVariant.LiquidityScore);
        Assert.Equal(0.7962m, defaultVariant.ChangePercent24Hours);
        Assert.Equal(5.1495m, defaultVariant.ChangePercent7Days);
        Assert.Equal(-4.0909m, defaultVariant.ChangePercent30Days);
        Assert.Equal(165, defaultVariant.TotalQuantity);
        Assert.Equal(5741.45m, defaultVariant.ListedValue);
        Assert.Contains("FieldTested", defaultVariant.AttributesJson, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RedlineIsIndexableWithItsItemFieldsAndBreadcrumb()
    {
        var page = await GetAsync(GameSlug, RedlineSlug);

        Assert.NotNull(page);
        Assert.Equal(IndexState.Indexable, page.IndexState);
        Assert.Equal(GameSlug, page.Game.Slug);
        Assert.Equal("AK-47 | Redline", page.Item.Name);
        Assert.Equal(RedlineSlug, page.Item.Slug);
        Assert.Equal("WeaponSkin", page.Item.ClassKey);
        Assert.Equal("Classified", page.Item.RarityName);
        Assert.Equal(
            [
                $"/{GameSlug}/",
                $"/{GameSlug}/rifles/",
                $"/{GameSlug}/rifles/ak-47/",
                $"/{GameSlug}/items/{RedlineSlug}/",
            ],
            page.Breadcrumb.Select(entry => entry.Path));
        Assert.Equal("AK-47 | Redline", page.Breadcrumb[^1].Name);
    }

    [Fact]
    public async Task RedlineIsFoundInThePhoenixCollectionAndCase()
    {
        var page = await GetAsync(GameSlug, RedlineSlug);

        Assert.NotNull(page);
        Assert.Contains(page.Collections, collection => collection is { Slug: "the-phoenix-collection", IsPageServed: true });
        var container = Assert.Single(page.Containers, container => container.Slug == "operation-phoenix-weapon-case");
        Assert.Equal(ContainerType.Case, container.ContainerType);
        Assert.True(container.IsPageServed);
        Assert.Equal("Classified", container.RarityName);
        Assert.False(container.IsSpecialItem);
        Assert.NotNull(container.DropProbability);
        Assert.InRange(container.DropProbability.Value, 0.0000000001m, 0.0320m);
    }

    [Fact]
    public async Task RedlineHasItsStoredHistory()
    {
        var page = await GetAsync(GameSlug, RedlineSlug);

        Assert.NotNull(page);
        await using var context = fixture.CreateContext();
        var variant = Assert.Single(page.Variants, candidate => candidate.Identifier == page.DefaultVariantIdentifier);
        var closes = await context.Set<ReferencePriceDaily>()
            .Where(daily => daily.VariantIdentifier == variant.Identifier && daily.ClosePrice != null)
            .Select(daily => daily.ClosePrice)
            .ToListAsync();
        Assert.NotEmpty(closes);
        Assert.Equal(closes.Count, variant.HistoryDays);
        Assert.Equal(closes.Min(), variant.HistoryLowPrice);
        Assert.Equal(closes.Max(), variant.HistoryHighPrice);
    }

    [Fact]
    public async Task RedlineIsAConstituentOfTheCs2Hundred()
    {
        var page = await GetAsync(GameSlug, RedlineSlug);

        Assert.NotNull(page);
        var membership = Assert.Single(page.IndexMemberships, membership => membership.IndexSlug == "cs2-100");
        Assert.Equal(0.05m, membership.Weight);
        Assert.True(membership.IsPageServed);
        Assert.Contains(page.Variants, variant => variant.Identifier == membership.VariantIdentifier);
    }

    [Fact]
    public async Task RelatedItemsAreDistinctOtherItemsWithTheirRarityStartingWithTheCollection()
    {
        var page = await GetAsync(GameSlug, RedlineSlug);

        Assert.NotNull(page);
        Assert.NotEmpty(page.RelatedItems);
        Assert.Equal(ItemPageRelatedItemGroup.SameCollection, page.RelatedItems[0].Group);
        Assert.NotNull(page.RelatedItems[0].RarityName);
        Assert.InRange(page.RelatedItems.Count, 1, 20);
        Assert.DoesNotContain(page.RelatedItems, related => related.Slug == RedlineSlug);
        Assert.Equal(page.RelatedItems.Count, page.RelatedItems.Select(related => related.Identifier).Distinct().Count());
    }

    [Fact]
    public async Task CharmWithoutPriceIsHiddenAndHasNoPrices()
    {
        var page = await GetAsync(GameSlug, "charm-lil-ava");

        Assert.NotNull(page);
        Assert.Equal(IndexState.Hidden, page.IndexState);
        Assert.NotEmpty(page.Variants);
        Assert.All(page.Variants, variant =>
        {
            Assert.Null(variant.ReferencePrice);
            Assert.Null(variant.LowestPrice);
            Assert.Equal(0, variant.MarketplaceCount);
        });
    }

    [Theory]
    [InlineData(GameSlug, "no-such-item")]
    [InlineData("no-such-game", RedlineSlug)]
    public async Task UnknownSlugReturnsNull(string gameSlug, string itemSlug)
    {
        var page = await GetAsync(gameSlug, itemSlug);

        Assert.Null(page);
    }

    [Fact]
    public async Task UncachedReadStaysWithinEightStatementsAndCachedReadRunsNone()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IItemPageQuery>();

        fixture.StatementCounter.Reset();
        var page = await query.GetAsync(GameSlug, RedlineSlug, CancellationToken.None);
        var uncachedCount = fixture.StatementCounter.Count;

        fixture.StatementCounter.Reset();
        var cachedPage = await query.GetAsync(GameSlug, RedlineSlug, CancellationToken.None);

        Assert.NotNull(page);
        Assert.InRange(uncachedCount, 1, 8);
        Assert.Equal(7, uncachedCount);
        Assert.NotNull(cachedPage);
        Assert.Equal(page.Item, cachedPage.Item);
        Assert.Equal(0, fixture.StatementCounter.Count);
    }

    [Theory]
    [InlineData("2")]
    [InlineData("1")] // Every shared word is common then, and is used all the same.
    public async Task AGameListedForSimilarNamesRelatesItemsByTheirRarestWordAndCanLeaveOutTheCategory(string commonWordMinimumItems)
    {
        await using var context = fixture.CreateContext();
        var names = await context.Set<Item>().Where(item => item.Game!.Slug == GameSlug).Select(item => new { item.Name, item.Slug }).ToListAsync();
        var pair = names
            .Select(item => (item.Slug, Word: ItemNameWords.Read(item.Name).FirstOrDefault(word => names.Count(other => ItemNameWords.Read(other.Name).Contains(word, StringComparer.OrdinalIgnoreCase)) == 2)))
            .First(item => item.Word is not null);
        await using var provider = CreateProvider(
            ("RelatedItems:Games:cs2:SameCategory", "false"),
            ("RelatedItems:CommonWordPercent", "0"),
            ("RelatedItems:CommonWordMinimumItems", commonWordMinimumItems));

        var page = await provider.GetRequiredService<IItemPageQuery>().GetAsync(GameSlug, pair.Slug, CancellationToken.None);

        Assert.NotNull(page);
        Assert.DoesNotContain(page.RelatedItems, related => related.Group == ItemPageRelatedItemGroup.SameCategory);
        Assert.All(
            page.RelatedItems.Where(related => related.Group == ItemPageRelatedItemGroup.SimilarName),
            related => Assert.Contains(ItemNameWords.Read(related.Name), word => names.Single(item => item.Slug == pair.Slug).Name.Contains(word, StringComparison.OrdinalIgnoreCase)));
        Assert.Contains(page.RelatedItems, related => related.Name.Contains(pair.Word!, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task AnUnlistedGameHasNoSimilarNames()
    {
        var page = await GetAsync(GameSlug, RedlineSlug);

        Assert.NotNull(page);
        Assert.DoesNotContain(page.RelatedItems, related => related.Group == ItemPageRelatedItemGroup.SimilarName);
    }

    [Fact]
    public async Task ItemLookupCanUseTheGameAndSlugKey()
    {
        await using var context = fixture.CreateContext();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT identifier FROM items WHERE game_identifier = 1 AND slug = 'ak-47-redline'",
            "items",
            "uq_items_game_identifier_slug");
    }

    [Fact]
    public async Task QueryResolvesAfterRegistration()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();

        Assert.IsType<ItemPageQuery>(scope.ServiceProvider.GetRequiredService<IItemPageQuery>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>());
    }

    private ServiceProvider CreateProvider(params (string Key, string Value)[] settings)
    {
        var configuration = new ConfigurationBuilder()
            .AddConfiguration(fixture.SampleConfiguration)
            .AddInMemoryCollection(settings.Select(setting => KeyValuePair.Create(setting.Key, (string?)setting.Value)))
            .Build();
        return fixture.CreateServiceProvider(services => services.AddItemPageQuery(configuration));
    }

    private async Task<ItemPageReadModel?> GetAsync(string gameSlug, string itemSlug)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IItemPageQuery>().GetAsync(gameSlug, itemSlug, CancellationToken.None);
    }
}
