using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;
using VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;
using static VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes.TableShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes;

public sealed class VariantPricesTableSourceTests
{
    [Fact]
    public async Task Every_variant_is_listed_and_stale_prices_are_marked()
    {
        var item = ItemPage(
            Variant(1, "field-tested", Price(20m), Price(18m, "Skinport")), Variant(2, "unpriced", null), Variant(3, "well-worn", Price(12m, ageMinutes: 5000)));

        var table = await BuildTableAsync(new VariantPricesTableSource(new FakeItemPageQuery(item), Table()), "ak-47-redline");

        Assert.Equal(["field-tested", "unpriced", "well-worn"], table.Cells("Variant"));
        Assert.Contains("$20.00", table.Rows[0].Cell("ReferencePrice"), StringComparison.Ordinal);
        Assert.Contains("title=\"Skinport, ", table.Rows[0].Cell("LowestPrice"), StringComparison.Ordinal);
        Assert.DoesNotContain("$", table.Rows[1].Cell("ReferencePrice"), StringComparison.Ordinal);
        Assert.Equal([false, false, true], table.Rows.Select(row => row.Stale));
    }

    [Theory]
    [InlineData("no-such-item")]
    [InlineData("")]
    [InlineData("ak-47-redline", "extra")]
    [InlineData]
    public async Task An_unknown_item_or_a_wrong_argument_gives_no_table(params string[] arguments) =>
        Assert.Null(await BuildAsync(new VariantPricesTableSource(new FakeItemPageQuery(ItemPage(Variant(1, "field-tested", Price(20m)))), Table()), arguments));

    [Fact]
    public async Task An_item_without_any_price_gives_no_table() =>
        Assert.Null(await BuildAsync(new VariantPricesTableSource(new FakeItemPageQuery(ItemPage(Variant(1, "field-tested", null))), Table()), "ak-47-redline"));

    [Fact]
    public async Task The_rows_are_capped()
    {
        var item = ItemPage([.. Enumerable.Range(0, ManyRows).Select(number => Variant(number, "variant-" + number, Price(1m)))]);

        Assert.Equal(MaximumRows, (await BuildTableAsync(new VariantPricesTableSource(new FakeItemPageQuery(item), Table()), "ak-47-redline")).Rows.Count);
    }
}
