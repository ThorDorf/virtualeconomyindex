using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;
using static VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes.TableShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes;

public sealed class MarketplacePriceLevelsTableSourceTests
{
    [Fact]
    public async Task Marketplaces_with_prices_are_listed_with_their_share_of_lowest_asks()
    {
        var source = new MarketplacePriceLevelsTableSource(
            new FakeMarketplaces(Marketplace("Alpha", itemCoverage: 1200, cheapestCount: 300, cheapestShare: 0.25m), Marketplace("Empty")), Table());

        var row = Assert.Single((await BuildTableAsync(source)).Rows);

        Assert.Equal("Alpha", row.Cell("Marketplace"));
        Assert.Equal("1,200", row.Cell("ItemsPriced"));
        Assert.Equal("300", row.Cell("CheapestCount"));
        Assert.Equal(Formatter.FormatSharePercent(25m), row.Cell("CheapestShare"));
        Assert.Null(await BuildAsync(source, "extra"));
    }

    [Fact]
    public async Task The_rows_are_capped()
    {
        var marketplaces = Enumerable.Range(0, ManyRows).Select(number => Marketplace("Name" + number, itemCoverage: 1)).ToArray();

        var table = await BuildTableAsync(new MarketplacePriceLevelsTableSource(new FakeMarketplaces(marketplaces), Table()));

        Assert.Equal(MaximumRows, table.Rows.Count);
    }
}
