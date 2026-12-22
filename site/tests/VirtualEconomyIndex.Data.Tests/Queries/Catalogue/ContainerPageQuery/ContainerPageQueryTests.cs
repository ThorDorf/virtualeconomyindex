using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ContainerPageQueryTests
{
    private const string GameSlug = "cs2";
    private const string KilowattSlug = "kilowatt-case";

    private readonly DatabaseFixture fixture;

    public ContainerPageQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task KilowattCaseHasItsPriceKeyAndContainerFields()
    {
        var page = await GetAsync(GameSlug, KilowattSlug);

        Assert.NotNull(page);
        Assert.Equal(GameSlug, page.Game.Slug);
        Assert.Equal("Kilowatt Case", page.Container.Name);
        Assert.Equal(KilowattSlug, page.Container.Slug);
        Assert.Equal(ContainerType.Case, page.Container.ContainerType);
        Assert.Equal(new DateOnly(2025, 2, 6), page.Container.ReleasedOn);
        Assert.False(string.IsNullOrEmpty(page.Container.AttributesJson));
        Assert.Equal(IndexState.Indexable, page.IndexState);

        Assert.NotNull(page.ReferencePrice);
        Assert.Equal(0.90m, page.ReferencePrice.Amount);
        Assert.Equal("USD", page.ReferencePrice.CurrencyCode);
        Assert.Null(page.ReferencePrice.MarketplaceName);
        Assert.Null(page.ReferencePrice.MarketplaceSlug);
        Assert.Equal(DateTimeKind.Utc, page.ReferencePrice.ObservedAtUtc.Kind);

        Assert.NotNull(page.Key);
        Assert.Equal("kilowatt-case-key", page.Key.Slug);
        Assert.NotNull(page.Key.ReferencePrice);
    }

    [Fact]
    public async Task KilowattCaseHasFiveTiersWhoseProbabilitiesSumToOne()
    {
        var page = await GetAsync(GameSlug, KilowattSlug);

        Assert.NotNull(page);
        Assert.Equal(5, page.Tiers.Count);
        Assert.Equal("standard", page.DefaultVariant!.Slug);
        Assert.NotNull(page.DefaultVariant.ChangePercent24Hours);
        Assert.Equal(["MilSpec", "Restricted", "Classified", "Covert", "RareSpecialItem"], page.Tiers.Select(tier => tier.RarityKey));
        Assert.Equal(1m, page.Tiers.Sum(tier => tier.TierProbability!.Value));
        Assert.All(page.Tiers, tier =>
        {
            Assert.NotEmpty(tier.Items);
            Assert.Equal(tier.TierProbability!.Value, tier.Items.Sum(item => item.ItemProbability!.Value), 9);
        });
        Assert.Contains(page.Tiers.Single(tier => tier.RarityKey == "RareSpecialItem").Items, item => item.IsSpecialItem);
    }

    [Fact]
    public async Task ContentItemsCarryTheirVariantsAndPriceRange()
    {
        var page = await GetAsync(GameSlug, KilowattSlug);

        Assert.NotNull(page);
        var items = page.Tiers.SelectMany(tier => tier.Items).ToList();
        Assert.Equal(6, items.Count);
        Assert.All(items, item =>
        {
            Assert.NotEmpty(item.Variants);
            Assert.NotNull(item.LowestVariantPrice);
            Assert.NotNull(item.HighestVariantPrice);
            Assert.True(item.LowestVariantPrice.Amount <= item.HighestVariantPrice.Amount);
            var amounts = item.Variants.Where(variant => variant.ReferencePriceAmount.HasValue).Select(variant => variant.ReferencePriceAmount!.Value).ToList();
            Assert.Equal(amounts.Min(), item.LowestVariantPrice.Amount);
            Assert.Equal(amounts.Max(), item.HighestVariantPrice.Amount);
        });
    }

    [Fact]
    public async Task KilowattCaseHasItsValuationAndNinetyDaysOfHistory()
    {
        var page = await GetAsync(GameSlug, KilowattSlug);

        Assert.NotNull(page);
        Assert.NotNull(page.Valuation);
        Assert.Equal(2.88m, page.Valuation.ExpectedValue);
        Assert.Equal(3.39m, page.Valuation.OpeningCost);
        Assert.Equal(0.8496m, page.Valuation.ReturnRatio);
        Assert.Equal(DateTimeKind.Utc, page.Valuation.CalculatedAtUtc.Kind);

        Assert.Equal(90, page.ValuationHistory.Count);
        Assert.Equal(page.ValuationHistory.OrderBy(point => point.Date).Select(point => point.Date), page.ValuationHistory.Select(point => point.Date));
        Assert.Equal(new DateOnly(2027, 1, 1), page.ValuationHistory[^1].Date);
        Assert.Equal(2.88m, page.ValuationHistory[^1].ExpectedValue);
        Assert.Equal(3.39m, page.ValuationHistory[^1].OpeningCost);
    }

    [Fact]
    public async Task KilowattCaseBelongsToTheKilowattCollection()
    {
        var page = await GetAsync(GameSlug, KilowattSlug);

        Assert.NotNull(page);
        var collection = Assert.Single(page.Collections);
        Assert.Equal("the-kilowatt-collection", collection.Slug);
    }

    [Theory]
    [InlineData(GameSlug, "ak-47-redline")]
    [InlineData(GameSlug, "no-such-case")]
    [InlineData("no-such-game", KilowattSlug)]
    public async Task WeaponSkinOrUnknownSlugReturnsNull(string gameSlug, string containerSlug)
    {
        var page = await GetAsync(gameSlug, containerSlug);

        Assert.Null(page);
    }

    [Fact]
    public async Task UncachedReadStaysWithinSevenStatementsAndCachedReadRunsNone()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<IContainerPageQuery>();

        fixture.StatementCounter.Reset();
        var page = await query.GetAsync(GameSlug, KilowattSlug, CancellationToken.None);
        var uncachedCount = fixture.StatementCounter.Count;

        fixture.StatementCounter.Reset();
        var cachedPage = await query.GetAsync(GameSlug, KilowattSlug, CancellationToken.None);

        Assert.NotNull(page);
        Assert.InRange(uncachedCount, 1, 7);
        Assert.NotNull(cachedPage);
        Assert.Equal(page.Container, cachedPage.Container);
        Assert.Equal(0, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task ContentsAreReadByThePrimaryKey()
    {
        await using var context = fixture.CreateContext();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT * FROM container_contents WHERE container_identifier = 1",
            "container_contents",
            "PRIMARY");
    }

    [Fact]
    public async Task QueryResolvesAfterRegistration()
    {
        await using var provider = CreateProvider();
        await using var scope = provider.CreateAsyncScope();

        Assert.IsType<ContainerPageQuery>(scope.ServiceProvider.GetRequiredService<IContainerPageQuery>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>());
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddContainerPageQuery(fixture.SampleConfiguration));

    private async Task<ContainerPageReadModel?> GetAsync(string gameSlug, string containerSlug)
    {
        await using var provider = CreateProvider();
        return await provider.GetRequiredService<IContainerPageQuery>().GetAsync(gameSlug, containerSlug, CancellationToken.None);
    }
}
