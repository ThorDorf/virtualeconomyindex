using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Queries;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class CalculatorPricesQueryTests
{
    private const string PinnedMarketHashName = "AK-47 | Redline (Field-Tested)";
    private const string GameSlug = "cs2";

    private readonly DatabaseFixture fixture;

    public CalculatorPricesQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task PinnedVariantByIdentifierAndByNameReturnsTheSameRow()
    {
        await using var provider = CreateProvider();
        var variantIdentifier = await FindPinnedVariantIdentifierAsync(provider);
        var query = provider.GetRequiredService<ICalculatorPricesQuery>();

        var byIdentifier = await query.GetAsync(new CalculatorPricesRequest(GameSlug, [variantIdentifier], []), CancellationToken.None);
        var byName = await query.GetAsync(new CalculatorPricesRequest(GameSlug, [], [PinnedMarketHashName]), CancellationToken.None);

        Assert.NotNull(byIdentifier);
        Assert.NotNull(byName);
        var first = Assert.Single(byIdentifier.Variants);
        var second = Assert.Single(byName.Variants);
        Assert.Equal(first, second with { Marketplaces = first.Marketplaces });
        Assert.Equal(first.Marketplaces, second.Marketplaces);

        Assert.Equal(variantIdentifier, first.Identifier);
        Assert.Equal(PinnedMarketHashName, first.MarketHashName);
        Assert.Equal("AK-47 | Redline", first.ItemName);
        Assert.Equal("ak-47-redline", first.ItemSlug);
        Assert.Equal("field-tested", first.VariantSlug);
        Assert.NotNull(first.ReferencePrice);
        Assert.Equal(31.65m, first.ReferencePrice.Amount);
        Assert.Null(first.ReferencePrice.MarketplaceName);
        Assert.Null(first.ReferencePrice.MarketplaceSlug);
        Assert.Equal(4, first.Marketplaces.Count);

        var skinport = Assert.Single(first.Marketplaces, marketplace => marketplace.MarketplaceSlug == "skinport");
        Assert.Equal("Skinport", skinport.ConnectorName);
        Assert.Equal(31.20m, skinport.LowestAsk.Amount);
        Assert.Equal(12, skinport.Quantity);
        Assert.Equal(35.40m, Assert.Single(first.Marketplaces, marketplace => marketplace.MarketplaceSlug == "steam-community-market").LowestAsk.Amount);
        Assert.Empty(byName.UnmatchedMarketHashNames);
    }

    [Fact]
    public async Task FeesHaveOneEntryPerDisplayedMarketplace()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ICalculatorPricesQuery>();

        var result = await query.GetAsync(new CalculatorPricesRequest(GameSlug, [], [PinnedMarketHashName]), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(["BitSkins", "Skinport", "SteamCommunityMarket", "Waxpeer"], result.Fees.Select(fee => fee.ConnectorName).Order(StringComparer.Ordinal));
        Assert.Equal(2m, result.Fees.Single(fee => fee.ConnectorName == "Waxpeer").Schedule.BuyerFeePercent);
    }

    [Fact]
    public async Task UnknownNameIsListedAsUnmatched()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ICalculatorPricesQuery>();

        var result = await query.GetAsync(new CalculatorPricesRequest(GameSlug, [], [PinnedMarketHashName, "No Such Item (Factory New)"]), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Single(result.Variants);
        Assert.Equal(["No Such Item (Factory New)"], result.UnmatchedMarketHashNames);
    }

    [Fact]
    public async Task NamesAreMatchedExactly()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ICalculatorPricesQuery>();

        var result = await query.GetAsync(new CalculatorPricesRequest(GameSlug, [], [PinnedMarketHashName.ToUpperInvariant()]), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Empty(result.Variants);
        Assert.Single(result.UnmatchedMarketHashNames);
    }

    [Fact]
    public async Task UnknownGameReturnsNull()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ICalculatorPricesQuery>();

        Assert.Null(await query.GetAsync(new CalculatorPricesRequest("no-such-game", [], [PinnedMarketHashName]), CancellationToken.None));
    }

    [Fact]
    public async Task EmptyRequestReturnsEmptyListsWithoutVariantStatements()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ICalculatorPricesQuery>();
        fixture.StatementCounter.Reset();

        var result = await query.GetAsync(new CalculatorPricesRequest(GameSlug, [], []), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Empty(result.Variants);
        Assert.Empty(result.UnmatchedMarketHashNames);
        Assert.Equal(4, result.Fees.Count);
        Assert.Equal(1, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task MoreThanTwoHundredEntriesThrow()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ICalculatorPricesQuery>();
        var identifiers = Enumerable.Range(1, 100).ToList();
        var names = Enumerable.Range(1, 101).Select(number => $"Name {number}").ToList();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => query.GetAsync(new CalculatorPricesRequest(GameSlug, identifiers, names), CancellationToken.None));

        var atTheLimit = Enumerable.Range(1, 100).Select(number => $"Name {number}").ToList();
        var result = await query.GetAsync(new CalculatorPricesRequest(GameSlug, identifiers, atTheLimit), CancellationToken.None);
        Assert.NotNull(result);
    }

    [Fact]
    public async Task SameRequestInAnotherOrderHitsTheCache()
    {
        await using var provider = CreateProvider();
        var variantIdentifier = await FindPinnedVariantIdentifierAsync(provider);
        var query = provider.GetRequiredService<ICalculatorPricesQuery>();
        string[] names = [PinnedMarketHashName, "Cache Test Item (Factory New)", "Another Cache Test Item"];

        var first = await query.GetAsync(new CalculatorPricesRequest(GameSlug, [variantIdentifier, 999999], names), CancellationToken.None);
        fixture.StatementCounter.Reset();
        var second = await query.GetAsync(new CalculatorPricesRequest(GameSlug, [999999, variantIdentifier], [names[2], names[0], names[1]]), CancellationToken.None);

        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.Equal(first.Variants.Select(variant => variant.Identifier), second.Variants.Select(variant => variant.Identifier));
        Assert.Equal(first.UnmatchedMarketHashNames, second.UnmatchedMarketHashNames);
        Assert.Equal(0, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task ColdCallUsesAtMostThreeStatements()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ICalculatorPricesQuery>();
        fixture.StatementCounter.Reset();

        var result = await query.GetAsync(new CalculatorPricesRequest(GameSlug, [], [PinnedMarketHashName, "Statement Budget Item"]), CancellationToken.None);

        Assert.NotNull(result);
        Assert.InRange(fixture.StatementCounter.Count, 1, 3);
    }

    [Fact]
    public async Task NameLookupCanUseTheUniqueNameIndex()
    {
        await using var provider = CreateProvider();
        var context = provider.GetRequiredService<VirtualEconomyIndexDbContext>();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT identifier FROM item_variants WHERE game_identifier = 1 AND market_hash_name IN ('AK-47 | Redline (Field-Tested)')",
            "item_variants",
            "uq_item_variants_game_identifier_market_hash_name");
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddCalculatorPricesQuery(fixture.SampleConfiguration));

    private static async Task<int> FindPinnedVariantIdentifierAsync(ServiceProvider provider)
    {
        var context = provider.GetRequiredService<VirtualEconomyIndexDbContext>();
        return await context.Set<ItemVariant>()
            .AsNoTracking()
            .Where(variant => variant.MarketHashName == PinnedMarketHashName)
            .Select(variant => variant.Identifier)
            .SingleAsync();
    }
}
