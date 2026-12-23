using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Items.Variant;
using VirtualEconomyIndex.Web.Pages.Items.WarframeSet;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;
using static VirtualEconomyIndex.Web.Tests.Pages.Items.Variant.VariantTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.WarframeSet;

/// <summary>The two tables of a Warframe item page: a set against its parts, and the ranks of a mod or an arcane.</summary>
public sealed class WarframeSetSectionTests
{
    private static readonly DisplayFormatter Formatter = DisplayFormatterFactory.Create(pageCurrency: new PlatinumPage());

    [Theory]
    [InlineData(25, 15, "The whole set costs 25 platinum. Bought one by one, its parts cost 35 platinum, which is 10 platinum more.")]
    [InlineData(40, 15, "The whole set costs 40 platinum. Bought one by one, its parts cost 35 platinum, which is 5 platinum less.")]
    [InlineData(35, 15, "The whole set costs 35 platinum, exactly what its parts cost one by one.")]
    [InlineData(35, null, "We do not have a price for the set and all of its parts, so they cannot be compared.")]
    public async Task The_set_is_compared_with_the_sum_of_its_parts(int set, int? barrel, string expected)
    {
        var model = await BuildAsync(WarframeItem(), set, barrel);

        Assert.Equal(expected, model!.Comparison);
        Assert.Equal(["2", "1", "1"], model.Rows.Select(row => row.QuantityText));

        // The item of the page is the barrel; the blueprint is outside the catalogue.
        Assert.Equal([null, null, "/warframe/items/akjagara-prime-set/"], model.Rows.Select(row => row.Path));
        Assert.Equal([true, false, false], model.Rows.Select(row => row.IsCurrent));
    }

    [Fact]
    public async Task The_ring_divides_the_price_among_the_parts_from_the_most_expensive_on()
    {
        var ring = (await BuildAsync(WarframeItem(), 25, 15))!.Ring!;

        Assert.Equal(["Barrel, 2 needed", "Blueprint"], ring.Pieces.Select(piece => piece.Name));
        Assert.Equal(["30", "5"], ring.Pieces.Select(piece => piece.Amount));
        Assert.Equal(("35", "25"), (ring.TotalText, ring.SetPrice));

        // Two pieces of at least one percent and two gaps of one leave 96 percent: six sevenths and one seventh of it.
        Assert.Equal(["83.29 16.71", "14.71 85.29"], ring.Pieces.Select(piece => piece.Dashes));
        Assert.Equal(["0", "-84.29"], ring.Pieces.Select(piece => piece.DashOffset));
        Assert.Contains("{0} platinum less than the whole set at 25 platinum", ring.PartsAreCheaper, StringComparison.Ordinal);
    }

    [Fact]
    public async Task There_is_no_ring_while_a_part_has_no_price() => Assert.Null((await BuildAsync(WarframeItem(), 25, null))!.Ring);

    [Fact]
    public async Task Another_game_has_no_such_table() => Assert.Null(await BuildAsync(StandardItem(), 25, 15));

    [Fact]
    public async Task The_ranks_are_listed_on_the_item_page_without_listings_and_liquidity()
    {
        var section = new OtherVariantsSection(Formatter, Localizer<OtherVariantsSection>());

        var model = Assert.IsType<OtherVariantsModel>(await section.BuildModelAsync(Context(WarframeItem(), 1, isVariantPage: false), CancellationToken.None));

        Assert.Equal("Price by rank", model.Heading);
        Assert.Equal(["Rank", "Reference price", "30 days"], model.Columns.Select(column => column.Header));
        Assert.Equal([null, "/warframe/items/ak-47-redline/rank-5/"], model.Rows.Select(row => row.Path));
    }

    private static ItemPageReadModel WarframeItem()
    {
        var item = MakeItem(MakeVariant(1, "unranked", "Unranked", Price(8m)), MakeVariant(2, "rank-5", "Rank 5", Price(120m)));
        return item with { Game = item.Game with { Slug = "warframe" } };
    }

    private static async Task<WarframeSetSectionModel?> BuildAsync(ItemPageReadModel item, decimal set, int? barrel)
    {
        var query = new FakeQuery(new WarframeSetReadModel(
            new WarframeSetItemReadModel(1, "Akjagara Prime Set", "akjagara-prime-set", 1, set),
            [
                new WarframeSetItemReadModel(item.Item.Identifier, "Akjagara Prime Barrel", "akjagara-prime-barrel", 2, barrel),
                new WarframeSetItemReadModel(null, "Akjagara Prime Blueprint", null, 1, 5m),
            ]));
        var section = new WarframeSetSection(query, Formatter, new VirtualEconomyIndex.Web.Tests.Pages.Items.Variant.FakeItemPictureColour(), Localizer<WarframeSetSection>());
        return (WarframeSetSectionModel?)await section.BuildModelAsync(Context(item, 1, isVariantPage: false), CancellationToken.None);
    }

    private sealed class PlatinumPage : IPageCurrency
    {
        public string? GameCurrencyCode => "PLATINUM";
    }

    private sealed class FakeQuery(WarframeSetReadModel model) : IWarframeSetQuery
    {
        public Task<WarframeSetReadModel?> GetAsync(int itemIdentifier, short gameIdentifier, CancellationToken cancellationToken) => Task.FromResult<WarframeSetReadModel?>(model);
    }
}
