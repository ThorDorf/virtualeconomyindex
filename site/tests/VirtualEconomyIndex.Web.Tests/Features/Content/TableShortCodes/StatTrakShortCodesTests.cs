using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;
using static VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes.TableShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes;

/// <summary>The tables and the figures that compare StatTrak with normal prices.</summary>
public sealed class StatTrakShortCodesTests
{
    private static readonly StatTrakPriceReadModel[] Pairs =
        [Pair("Knife", 100m, 90m), Pair("Rifle", 20m, 30m), Pair("Rifle", 10m, 30m), Pair("Pistol", 0.5m, 1m)];

    [Fact]
    public async Task The_largest_premium_comes_first_and_every_item_once()
    {
        var table = await BuildTableAsync(new StatTrakPremiumTableSource(new FakeQuery(Pairs), Table(options => options.MinimumStatTrakListPrice = 5m)), "stattrak", "10");

        Assert.Equal(2, table.Rows.Count);
        Assert.Contains("Rifle", table.Rows[0].Cell("Item"), StringComparison.Ordinal);
        Assert.Contains("200", table.Rows[0].Cell("Difference"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_cheaper_list_holds_only_clear_savings()
    {
        async Task<TableBlockViewModel?> BuildCheaperAsync(decimal minimumSaving) => await BuildAsync(
            new StatTrakPremiumTableSource(new FakeQuery(Pairs), Table(options => options.MinimumStatTrakSavingPercent = minimumSaving)), "stattrak-cheaper", "10");

        Assert.Contains("Knife", Assert.Single((await BuildCheaperAsync(5m))!.Rows).Cell("Item"), StringComparison.Ordinal);
        Assert.Null(await BuildCheaperAsync(15m));
        Assert.Null(await BuildAsync(new StatTrakPremiumTableSource(new FakeQuery(Pairs), Table()), "souvenir", "10"));
    }

    [Fact]
    public async Task Prices_are_grouped_by_step_and_a_small_group_is_left_out()
    {
        static void Configure(TableShortCodeOptions options)
        {
            options.StatTrakPriceSteps.Add(1m);
            options.StatTrakPriceSteps.Add(50m);
        }

        var all = await BuildTableAsync(new StatTrakPremiumByPriceTableSource(new FakeQuery(Pairs), Formatter, Table(options =>
        {
            Configure(options);
            options.MinimumStatTrakPairs = 1;
        })));
        var large = await BuildTableAsync(new StatTrakPremiumByPriceTableSource(new FakeQuery(Pairs), Formatter, Table(options =>
        {
            Configure(options);
            options.MinimumStatTrakPairs = 2;
        })));

        Assert.Equal(["Under $1.00", "$1.00 to $50.00", "$50.00 and more"], all.Cells("PriceWithoutStatTrak"));
        Assert.Equal(["$1.00 to $50.00"], large.Cells("PriceWithoutStatTrak"));
        Assert.Contains("125", large.Rows[0].Cell("TypicalDifference"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_text_can_quote_the_typical_premium_the_share_and_the_count()
    {
        // The premiums are -10, 50, 100 and 200 percent.
        Assert.Contains("75", Render(await ResolveAsync(1, "typical-premium")), StringComparison.Ordinal);
        Assert.Equal(Formatter.FormatSharePercent(25m), Render(await ResolveAsync(1, "cheaper-share")));
        Assert.Equal("4", Render(await ResolveAsync(1, "compared")));
        Assert.Null(await ResolveAsync(1, "unknown"));
        Assert.Null(await ResolveAsync(5, "compared"));
    }

    [Fact]
    public void No_pairs_have_no_typical_premium()
    {
        Assert.Null(StatTrakStatistics.TypicalPremiumPercent([]));
        Assert.Equal(0m, StatTrakStatistics.CheaperSharePercent([]));
    }

    private static async Task<VirtualEconomyIndex.Web.Features.Content.ShortCodes.ShortCodeResult?> ResolveAsync(int minimumPairs, string figure) =>
        await new StatTrakShortCodeResolver(
            new FakeQuery(Pairs), Values, Options(), Microsoft.Extensions.Options.Options.Create(new TableShortCodeOptions { MinimumStatTrakPairs = minimumPairs }))
            .ResolveAsync(Invocation("stattrak", figure), GameContext, CancellationToken.None);

    private static StatTrakPriceReadModel Pair(string name, decimal normal, decimal statTrak) => new(name, "Field-Tested", null, normal, statTrak, ObservedAtUtc);

    private sealed class FakeQuery(IReadOnlyList<StatTrakPriceReadModel> pairs) : IStatTrakPriceQuery
    {
        public Task<IReadOnlyList<StatTrakPriceReadModel>> GetAsync(string gameSlug, int minimumMarketplaceCount, CancellationToken cancellationToken) => Task.FromResult(pairs);
    }
}
