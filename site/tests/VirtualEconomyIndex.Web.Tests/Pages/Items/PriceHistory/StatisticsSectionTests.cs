using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Items.PriceHistory;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;
using static VirtualEconomyIndex.Web.Tests.Pages.Items.Variant.VariantTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.PriceHistory;

public sealed class StatisticsSectionTests
{
    private static async Task<StatisticsModel> BuildAsync(VariantPageReadModel? page, IPageCurrency? pageCurrency = null) =>
        Assert.IsType<StatisticsModel>(await BuildModelAsync(page, variantIdentifier: 2, pageCurrency));

    private static ValueTask<object?> BuildModelAsync(VariantPageReadModel? page, int variantIdentifier, IPageCurrency? pageCurrency = null)
    {
        var section = new StatisticsSection(
            new FakeVariantPageQuery(page),
            DisplayFormatterFactory.Create(pageCurrency: pageCurrency),
            Localizer<StatisticsSection>(),
            Options.Create(new ItemPriceHistoryOptions()),
            Options.Create(new ItemPageOptions()));
        return section.BuildModelAsync(Context(StandardItem(), variantIdentifier), CancellationToken.None);
    }

    private static string Value(StatisticsModel model, string label) => model.Tiles.Single(tile => tile.Label == label).Value;

    private static MarketplaceComparisonRowReadModel Bid(string name, decimal bid, PriceFreshness freshness) =>
        Row(name, 31m) with { HighestBuyOrderPrice = Price(bid, name), Freshness = freshness };

    [Fact]
    public async Task Every_known_number_is_there_with_a_methodology_link_and_an_unknown_one_is_left_out()
    {
        var model = await BuildAsync(VariantPage(StandardItem(), 2, IndexState.NoIndex));

        Assert.Equal("How easily it sells", model.Heading);
        Assert.Equal(["For sale now", "Liquidity score, out of 100"], model.Tiles.Select(tile => tile.Label));
        Assert.All(model.Tiles, tile => Assert.StartsWith("/methodology/", tile.MethodologyPath, StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_game_with_its_own_currency_has_a_price_range_and_no_listings_or_liquidity_score()
    {
        var page = VariantPage(StandardItem(), 2, IndexState.NoIndex) with { Statistics = [new(30, 4100m, 3900m, 4000m, null, true)] };

        var model = await BuildAsync(page, new FixedPageCurrency());

        Assert.Equal("Price range", model.Heading);
        Assert.Equal(["30 day high", "30 day low"], model.Tiles.Select(tile => tile.Label));
        Assert.Equal("4,100 gp", Value(model, "30 day high"));
    }

    [Fact]
    public async Task A_lone_number_gets_no_section_of_its_own()
    {
        Assert.Null(await BuildModelAsync(VariantPage(StandardItem(), 2, IndexState.NoIndex), variantIdentifier: 2, new FixedPageCurrency()));
        Assert.Null(await BuildModelAsync(VariantPage(StandardItem(), 2, IndexState.NoIndex, Bid("Skinport", 29.50m, PriceFreshness.Current)), variantIdentifier: 2, new FixedPageCurrency()));
    }

    [Fact]
    public async Task The_values_come_from_the_read_models()
    {
        var page = VariantPage(StandardItem(), 2, IndexState.NoIndex, Bid("Skinport", 29.50m, PriceFreshness.Current), Bid("DMarket", 30m, PriceFreshness.Stale));

        var model = await BuildAsync(page);

        Assert.Equal("$29.50", Value(model, "Highest buy order"));
        Assert.Equal("1,200", Value(model, "For sale now"));
        Assert.Equal("70", Value(model, "Liquidity score, out of 100"));
        Assert.Equal("Medium", model.Tiles.Single(tile => tile.Label == "Liquidity score, out of 100").Note);
    }

    [Fact]
    public async Task A_variant_without_a_price_has_no_numbers_section()
    {
        Assert.Null(await BuildModelAsync(VariantPage(StandardItem(), 3, IndexState.NoIndex), variantIdentifier: 3));
    }

    [Fact]
    public async Task A_game_whose_one_price_source_is_not_a_shop_has_no_numbers_section()
    {
        var section = new StatisticsSection(
            new FakeVariantPageQuery(VariantPage(StandardItem(), 2, IndexState.NoIndex)),
            DisplayFormatterFactory.Create(),
            Localizer<StatisticsSection>(),
            Options.Create(new ItemPriceHistoryOptions()),
            Options.Create(new ItemPageOptions { GamesWithOnePriceSource = [StandardItem().Game.Slug] }));

        Assert.Null(await section.BuildModelAsync(Context(StandardItem(), 2), CancellationToken.None));
    }

    [Fact]
    public async Task An_item_without_a_variant_has_no_tiles()
    {
        var section = new StatisticsSection(
            new FakeVariantPageQuery(null),
            DisplayFormatterFactory.Create(),
            Localizer<StatisticsSection>(),
            Options.Create(new ItemPriceHistoryOptions()),
            Options.Create(new ItemPageOptions()));
        var context = new ItemPageContext(MakeItem(), null, false, null, ChartRange.NinetyDays);

        Assert.Null(await section.BuildModelAsync(context, CancellationToken.None));
    }
}
