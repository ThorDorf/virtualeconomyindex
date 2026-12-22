using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;
using VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;
using static VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes.TableShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes;

public sealed class IndexConstituentsTableSourceTests
{
    private static IndexConstituentsTableSource Source(int count) =>
        new(
            new FakeIndexPageQuery(IndexPage() with
            {
                Constituents = [.. Enumerable.Range(0, count).Select(number => new IndexPageConstituentReadModel(
                    number + 1, number, "Item " + number, "item-" + number, "Field-Tested", "field-tested", 0.05m, number == 0 ? Price(10m) : null, null)
                {
                    PagePath = number == 0 ? "/cs2/cases/item-0/" : null,
                })],
            }),
            Table());

    [Fact]
    public async Task The_largest_constituents_are_listed_with_weight_and_price()
    {
        var table = await BuildTableAsync(Source(5), "cs2-100", "2");

        Assert.Contains("VEI CS2 100", table.Caption, StringComparison.Ordinal);
        Assert.Equal(2, table.Rows.Count);
        Assert.Contains("href=\"/cs2/cases/item-0/\"", table.Rows[0].Cell("Item"), StringComparison.Ordinal);
        Assert.DoesNotContain("href", table.Rows[1].Cell("Item"), StringComparison.Ordinal);
        Assert.Equal(Formatter.FormatSharePercent(5m), table.Rows[0].Cell("Weight"));
        Assert.Contains("$10.00", table.Rows[0].Cell("ReferencePrice"), StringComparison.Ordinal);
        Assert.DoesNotContain("$", table.Rows[1].Cell("ReferencePrice"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("no-such-index", "10")]
    [InlineData("cs2-100")]
    [InlineData("cs2-100", "ten")]
    public async Task An_unknown_index_or_a_wrong_argument_gives_no_table(params string[] arguments) =>
        Assert.Null(await BuildAsync(Source(5), arguments));

    [Fact]
    public async Task The_count_is_capped() => Assert.Equal(MaximumRows, (await BuildTableAsync(Source(ManyRows), "cs2-100", "1000")).Rows.Count);
}
