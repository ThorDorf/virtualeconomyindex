using System.Globalization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.ItemPriceBrackets;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.ItemPriceBrackets;

public sealed class ItemPriceBracketTests
{
    private const string UnderSlug = "rifles-under-10-dollars";
    private const string CheapestSlug = "cheapest-rifles";

    private readonly FakeQuery query = new();
    private readonly ItemPriceBracketOptions options = new() { ItemCount = 3, MinimumItemCount = 2 };

    public ItemPriceBracketTests() => options.Games["cs2"] = new Dictionary<string, ItemPriceBracketDefinition>(StringComparer.Ordinal)
    {
        [UnderSlug] = new() { SortOrder = 2, CategoryPath = "rifles", MaximumPrice = 10 },
        [CheapestSlug] = new() { SortOrder = 1, CategoryPath = "rifles" },
        ["cheapest-pistols"] = new() { SortOrder = 3, CategoryPath = "pistols" },
    };

    [Fact]
    public async Task ABudgetStartsWithTheBestThatFitsAndTheOthersWithTheCheapest()
    {
        query.Prices = [9m, 5m, 1m];

        Assert.NotNull(await CreateReader().ReadAsync("cs2", UnderSlug, CancellationToken.None));
        Assert.Equal((new ItemListFilter(null, 0m, 10m) { IsFixed = true }, ItemListSort.PriceDescending, 3), query.LastRequest);

        Assert.NotNull(await CreateReader().ReadAsync("cs2", CheapestSlug, CancellationToken.None));
        Assert.Equal((new ItemListFilter(null, 0m, null) { IsFixed = true }, ItemListSort.PriceAscending, 3), query.LastRequest);
    }

    [Fact]
    public async Task ANearlyEmptyListAndOneThatIsNotConfiguredAreNotFound()
    {
        query.Prices = [9m];

        Assert.Null(await CreateReader().ReadAsync("cs2", UnderSlug, CancellationToken.None));
        Assert.Null(await CreateReader().ReadAsync("cs2", "no-such-list", CancellationToken.None));
        Assert.Null(await CreateReader().ReadAsync("osrs", UnderSlug, CancellationToken.None));
    }

    [Theory]
    [InlineData("cs2", UnderSlug, true)]
    [InlineData("cs2", "prayer-training", false)]
    [InlineData("osrs", UnderSlug, false)]
    public void OnlyTheAddressOfAConfiguredListMatches(string gameSlug, string listSlug, bool isMatch) => Assert.Equal(
        isMatch,
        new ItemPriceBracketRouteConstraint(Options.Create(options)).Match(
            null, null, "listSlug", new RouteValueDictionary { ["gameSlug"] = gameSlug, ["listSlug"] = listSlug }, RouteDirection.IncomingRequest));

    [Fact]
    public void TheListsOfAWeaponComeInTheirOrder() => Assert.Equal([CheapestSlug, UnderSlug], options.SlugsOf("cs2", "rifles"));

    [Fact]
    public void EveryConfiguredAddressSaysWhatItsListHolds()
    {
        using var factory = new HostingWebApplicationFactory();
        var configured = ((IConfiguration)factory.Services.GetService(typeof(IConfiguration))!).GetSection(ItemPriceBracketOptions.SectionName).Get<ItemPriceBracketOptions>()!;

        Assert.All(configured.Games["cs2"], list => Assert.True(
            list.Value.MaximumPrice is { } price
                ? list.Key.EndsWith("-under-" + price.ToString(CultureInfo.InvariantCulture) + "-dollars", StringComparison.Ordinal)
                : list.Key.StartsWith("cheapest-", StringComparison.Ordinal),
            list.Key));
        Assert.Equal(configured.Games["cs2"].Count, configured.Games["cs2"].Values.Select(list => list.SortOrder).Distinct().Count());
    }

    private ItemPriceBracketReader CreateReader() => new(query, Options.Create(options));

    private sealed class FakeQuery : IItemListQuery
    {
        public IReadOnlyList<decimal> Prices { get; set; } = [];

        public (ItemListFilter Filter, ItemListSort Sort, int PageSize) LastRequest { get; private set; }

        public Task<ItemListReadModel?> GetAsync(
            string gameSlug, string? categoryPath, ItemListFilter filter, ItemListSort sort, PagedRequest page, CancellationToken cancellationToken)
        {
            LastRequest = (filter, sort, page.PageSize);
            return Task.FromResult<ItemListReadModel?>(new ItemListReadModel(
                new ItemListGameReadModel(1, gameSlug, "Counter-Strike 2", "CS2"),
                new ItemListCategoryReadModel(categoryPath!, "Rifles"),
                [],
                [.. Prices.Select(price => new ItemListItemReadModel(
                    "Rifle", "rifle", null, null, null, null, new PriceReadModel(price, "USD", null, null, DateTime.UnixEpoch), null, null, null, 1, 0, 0m, []))],
                Prices.Count));
        }
    }
}
