using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;
using static VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes.TableShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes;

/// <summary>The two tables of cases, <c>case-returns</c> and <c>case-prices</c>.</summary>
public sealed class CaseTableSourcesTests
{
    private static ContainerListContainerReadModel Container(
        string name,
        ContainerType type = ContainerType.Case,
        ItemStatus status = ItemStatus.Active,
        PriceReadModel? price = null,
        decimal? returnRatio = null,
        int valuationDay = 18) =>
        new(1, type, name, name.ToLowerInvariant(), null, null, null, status, price, 1.5m, -2m, 0, 1.25m, 2.5m, returnRatio, new DateOnly(2026, 12, valuationDay), []);

    [Fact]
    public async Task Case_returns_lists_valued_cases_in_the_order_of_the_query()
    {
        var query = new FakeContainerListQuery(
            Container("First", returnRatio: 0.7m), Container("Capsule", ContainerType.Capsule, returnRatio: 0.6m), Container("Unvalued"),
            Container("ValuedLongAgo", returnRatio: 0.6m, valuationDay: 1), Container("Second", returnRatio: 1.25m, valuationDay: 17));

        var table = await BuildTableAsync(new CaseReturnsTableSource(query, Table()));

        Assert.Equal(ContainerListSort.ReturnRatioDescending, query.Sort);
        Assert.Equal(["<a href=\"/cs2/cases/first/\">First</a>", "<a href=\"/cs2/cases/second/\">Second</a>"], table.Cells("Case"));
        Assert.Equal(Formatter.FormatChangePercent(-30m), System.Net.WebUtility.HtmlDecode(table.Rows[0].Cell("ReturnOnInvestment")));
        Assert.Equal(Formatter.FormatChangePercent(25m), System.Net.WebUtility.HtmlDecode(table.Rows[1].Cell("ReturnOnInvestment")));
        Assert.Equal("$1.25", table.Rows[0].Cell("ExpectedValue"));
        Assert.Equal("$2.50", table.Rows[0].Cell("OpeningCost"));
        Assert.Contains("18 Dec 2026", table.SourceNote, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("active", "Active")]
    [InlineData("discontinued", "Old")]
    [InlineData("all", "Active,Old")]
    public async Task Case_prices_filters_by_drop_pool_status(string argument, string expected)
    {
        var query = new FakeContainerListQuery(
            Container("Active", price: Price(1m)),
            Container("Old", status: ItemStatus.Discontinued, price: Price(9m, ageMinutes: 5000)),
            Container("Unpriced"),
            Container("Package", ContainerType.Package, price: Price(1m)));

        var table = await BuildTableAsync(new CasePricesTableSource(query, Table()), argument);

        Assert.Equal(expected, string.Join(',', table.Cells("Case").Select(cell => cell.Split('>')[1].Split('<')[0])));
        Assert.Equal(argument != "active", table.Rows.Any(row => row.Stale));
    }

    [Fact]
    public async Task Wrong_arguments_give_no_table()
    {
        var query = new FakeContainerListQuery(Container("First", price: Price(1m), returnRatio: 1m));

        Assert.Null(await BuildAsync(new CasePricesTableSource(query, Table())));
        Assert.Null(await BuildAsync(new CasePricesTableSource(query, Table()), "retired"));
        Assert.Null(await BuildAsync(new CaseReturnsTableSource(query, Table()), "extra"));
    }

    [Fact]
    public async Task A_period_without_any_change_has_no_column()
    {
        var query = new FakeContainerListQuery(Container("First", price: Price(1m)) with { ChangePercent7Days = 1m, ChangePercent30Days = null });

        var table = await BuildTableAsync(new CasePricesTableSource(query, Table()), "all");

        Assert.Equal(["Case", "ReferencePrice", "Change7Days"], table.Columns.Select(column => column.Key));
    }

    [Fact]
    public async Task The_rows_are_capped()
    {
        var query = new FakeContainerListQuery([.. Enumerable.Range(0, ManyRows).Select(number => Container("Case" + number, price: Price(1m), returnRatio: 1m))]);

        Assert.Equal(MaximumRows, (await BuildTableAsync(new CaseReturnsTableSource(query, Table()))).Rows.Count);
        Assert.Equal(MaximumRows, (await BuildTableAsync(new CasePricesTableSource(query, Table()), "all")).Rows.Count);
    }

    private sealed class FakeContainerListQuery(params ContainerListContainerReadModel[] containers) : IContainerListQuery
    {
        public ContainerListSort? Sort { get; private set; }

        public Task<ContainerListReadModel?> GetAsync(string gameSlug, ContainerType? containerType, ContainerListSort sort, PagedRequest page, CancellationToken cancellationToken)
        {
            Sort = sort;
            return Task.FromResult<ContainerListReadModel?>(
                new ContainerListReadModel(new ContainerListGameReadModel(1, "cs2", "Counter-Strike 2", "CS2"), containers, containers.Length));
        }
    }
}
