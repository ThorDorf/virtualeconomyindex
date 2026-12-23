using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;
using static VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes.TableShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes;

public sealed class PriceRankingTableSourceTests
{
    [Fact]
    public async Task The_cheapest_items_name_the_marketplace_that_asks_the_least()
    {
        var query = new FakePriceRankingQuery("Knives", Row("Navaja Knife", "Field-Tested", 30m, 3));
        var source = new CheapestTableSource(query, new FakeLinkBuilder(), Values, Table(options => options.MinimumMarketplaceCounts["cs2"] = 3));

        var table = await BuildTableAsync(source, "knives", "20");

        Assert.Equal(new PriceRankingRequest("cs2", "knives", PriceRankingDirection.Cheapest, 3, 20), query.Requested);
        Assert.Contains("Knives", table.Caption, StringComparison.Ordinal);
        Assert.Contains("Navaja Knife (Field-Tested)", table.Rows[0].Cell("Item"), StringComparison.Ordinal);
        Assert.Contains("$29.00", table.Rows[0].Cell("LowestPrice"), StringComparison.Ordinal);
        Assert.Contains("href=\"/go/skinport/\"", table.Rows[0].Cell("AskedOn"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_game_with_one_exchange_shows_no_marketplace_and_no_variant()
    {
        var query = new FakePriceRankingQuery(null, Row("Twisted bow", "Standard", 1_500_000_000m, 1));

        var cheapest = await BuildTableAsync(new CheapestTableSource(query, new FakeLinkBuilder(), Values, Table()), "all", "5");
        var expensive = await BuildTableAsync(new MostExpensiveTableSource(query, new FakeLinkBuilder(), Values, Table()), "all", "5");

        Assert.Equal((null, PriceRankingDirection.MostExpensive), (query.Requested!.CategoryPath, query.Requested.Direction));
        Assert.All([cheapest, expensive], table =>
        {
            Assert.DoesNotContain(table.Columns, column => column.Key == "AskedOn");
            Assert.Contains("Twisted bow</a>", table.Rows[0].Cell("Item"), StringComparison.Ordinal);
        });
    }

    [Fact]
    public async Task A_change_that_no_item_has_yet_gets_no_column()
    {
        var row = Row("Booster Cookie", "Standard", 14_499_999m, 1) with { ChangePercent30Days = null };

        var table = await BuildTableAsync(new MostExpensiveTableSource(new FakePriceRankingQuery(null, row), new FakeLinkBuilder(), Values, Table()), "all", "5");

        Assert.Equal(["Item", "ReferencePrice", "Change7Days"], table.Columns.Select(column => column.Key));
    }

    [Fact]
    public async Task Items_of_one_name_are_looked_up_by_a_part_of_their_name_and_not_by_category()
    {
        var query = new FakePriceRankingQuery(null, Row("Charizard 4/102 Base Set", "Holofoil", 1_000m, 1));

        var table = await BuildTableAsync(new MostExpensiveNamedTableSource(query, new FakeLinkBuilder(), Values, Table()), "charizard", "15");

        Assert.Equal(new PriceRankingRequest("cs2", null, PriceRankingDirection.MostExpensive, 1, 15, "charizard"), query.Requested);
        Assert.False(string.IsNullOrWhiteSpace(table.Caption));
        Assert.DoesNotContain("Caption", table.Caption, StringComparison.Ordinal);
        Assert.Contains("Charizard 4/102 Base Set (Holofoil)", table.Rows[0].Cell("Item"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("knives")]
    [InlineData("knives", "many")]
    [InlineData("", "5")]
    [InlineData("knives", "5", "more")]
    public async Task Wrong_arguments_give_no_table(params string[] arguments) =>
        Assert.Null(await BuildAsync(new CheapestTableSource(new FakePriceRankingQuery(null, Row("Item", "Standard", 1m, 1)), new FakeLinkBuilder(), Values, Table()), arguments));

    [Fact]
    public async Task No_prices_give_no_table() =>
        Assert.Null(await BuildAsync(new CheapestTableSource(new FakePriceRankingQuery(null), new FakeLinkBuilder(), Values, Table()), "all", "5"));

    private static PriceRankingRowReadModel Row(string name, string variant, decimal price, int marketplaceCount) =>
        new(name, variant, "item", variant.ToLowerInvariant(), "/cs2/items/item/", Price(price), Price(price - 1m, "Skinport"), 1m, -2m, marketplaceCount, "skinport");

    private sealed class FakePriceRankingQuery(string? categoryName, params PriceRankingRowReadModel[] rows) : IPriceRankingQuery
    {
        public PriceRankingRequest? Requested { get; private set; }

        public Task<PriceRankingReadModel?> GetAsync(PriceRankingRequest request, CancellationToken cancellationToken)
        {
            Requested = request;
            return Task.FromResult<PriceRankingReadModel?>(new PriceRankingReadModel(categoryName, rows));
        }
    }
}
