using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;
using static VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes.TableShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes;

public sealed class MoversTableSourceTests
{
    [Theory]
    [InlineData("gainers", "24h", MoversDirection.Gainers, MoversWindowKeys.Hours24, "24 hours")]
    [InlineData("losers", "7d", MoversDirection.Losers, MoversWindowKeys.Days7, "7 days")]
    [InlineData("losers", "30d", MoversDirection.Losers, MoversWindowKeys.Days30, "30 days")]
    public async Task The_arguments_choose_direction_window_and_count(string direction, string window, MoversDirection expectedDirection, string expectedWindow, string expectedText)
    {
        var query = new FakeMoversQuery(5);

        var table = await BuildTableAsync(new MoversTableSource(query, Table()), direction, window, "3");

        Assert.Equal((expectedWindow, expectedDirection), query.Requested);
        Assert.Contains(expectedText, table.Caption, StringComparison.Ordinal);
        Assert.Equal(3, table.Rows.Count);
        Assert.Equal("<a href=\"/cs2/items/item-0/\">Item 0 (Field-Tested)</a>", table.Rows[0].Cell("Item"));
        Assert.Contains("$10.00", table.Rows[0].Cell("ReferencePrice"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("gainers", "24h")]
    [InlineData("winners", "24h", "3")]
    [InlineData("gainers", "90d", "3")]
    [InlineData("gainers", "24h", "0")]
    [InlineData("gainers", "24h", "-1")]
    [InlineData("gainers", "24h", "many")]
    public async Task Wrong_arguments_give_no_table(params string[] arguments) =>
        Assert.Null(await BuildAsync(new MoversTableSource(new FakeMoversQuery(5), Table()), arguments));

    [Fact]
    public async Task An_unknown_game_gives_no_table() =>
        Assert.Null(await BuildAsync(new MoversTableSource(new FakeMoversQuery(null), Table()), "gainers", "24h", "3"));

    [Fact]
    public async Task The_count_is_capped() =>
        Assert.Equal(MaximumRows, (await BuildTableAsync(new MoversTableSource(new FakeMoversQuery(ManyRows), Table()), "gainers", "24h", "1000")).Rows.Count);

    private sealed class FakeMoversQuery(int? count) : IMoversQuery
    {
        public (string Window, MoversDirection Direction)? Requested { get; private set; }

        public Task<MoversReadModel?> GetAsync(string gameSlug, string windowKey, MoversDirection direction, CancellationToken cancellationToken)
        {
            Requested = (windowKey, direction);
            return Task.FromResult(count is null
                ? null
                : new MoversReadModel(
                    new MoversGameReadModel(1, "cs2", "Counter-Strike 2", "CS2"),
                    windowKey,
                    direction,
                    ObservedAtUtc,
                    [.. Enumerable.Range(0, count.Value).Select(number => new MoversRowReadModel(
                        number + 1, number, "Item " + number, "item-" + number, "Field-Tested", "field-tested", null, null, Price(10m), 8m, 25m, null))]));
        }
    }
}
