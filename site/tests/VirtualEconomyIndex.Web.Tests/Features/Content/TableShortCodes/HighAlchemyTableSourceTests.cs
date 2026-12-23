using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;
using static VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes.TableShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes;

public sealed class HighAlchemyTableSourceTests
{
    [Fact]
    public async Task Items_are_ranked_by_what_the_buy_limit_and_the_time_allow()
    {
        // 100 casts an hour and a limit that starts again after 4 hours: 400 casts at most.
        var table = await BuildTableAsync(
            Create(Item("Rare", 900m, 10, 5000m), Item("Common", 100m, 11000, 5000m), Item("Untraded", 5000m, 100, 50m), Item("No limit", 5000m, null, 5000m)), "10");

        Assert.Equal(["Common", "Rare"], table.Cells("Item"));
        Assert.Contains("40", table.Rows[0].Cell("ProfitPerBuyLimit"), StringComparison.Ordinal);
        Assert.Contains("nature rune", table.SourceNote, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_game_without_the_spell_and_a_missing_rune_give_no_table()
    {
        Assert.Null(await BuildAsync(Create(null), "10"));
        Assert.Null(await BuildAsync(Create(), "10"));
        Assert.Null(await Create(Item("Common", 100m, 100, 5000m)).BuildAsync(["10"], new ShortCodeContext("/learn/x/", "rust"), CancellationToken.None));
    }

    private static HighAlchemyItemReadModel Item(string name, decimal profit, int? buyLimit, decimal? dailyVolume) =>
        new(name, null, 1000m, 1000m + profit, profit, buyLimit, dailyVolume);

    private static HighAlchemyTableSource Create(params HighAlchemyItemReadModel[]? items)
    {
        var lists = new ItemPriceListOptions();
        lists.Games["cs2"] = new ItemPriceListGameOptions();
        return new HighAlchemyTableSource(
            new FakeQuery(items),
            Microsoft.Extensions.Options.Options.Create(lists),
            Formatter,
            Table(options => options.HighAlchemy["cs2"] = new HighAlchemyOptions { RuneName = "Nature rune", CastsPerHour = 100, BuyLimitHours = 4 }));
    }

    private sealed class FakeQuery(HighAlchemyItemReadModel[]? items) : IHighAlchemyQuery
    {
        public Task<HighAlchemyReadModel?> GetAsync(HighAlchemyRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(items is null ? null : new HighAlchemyReadModel(100m, ObservedAtUtc, items));
    }
}
