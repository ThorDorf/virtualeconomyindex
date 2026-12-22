using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Items.PriceHistory;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;
using static VirtualEconomyIndex.Web.Tests.Pages.Items.Variant.VariantTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.PriceHistory;

public sealed class StatisticsSectionTests
{
    private static async Task<StatisticsModel> BuildAsync(VariantPageReadModel? page) =>
        Assert.IsType<StatisticsModel>(await BuildModelAsync(page, variantIdentifier: 2));

    private static ValueTask<object?> BuildModelAsync(VariantPageReadModel? page, int variantIdentifier)
    {
        var section = new StatisticsSection(
            new FakeVariantPageQuery(page),
            DisplayFormatterFactory.Create(),
            Localizer<StatisticsSection>(),
            Options.Create(new ItemPriceHistoryOptions()));
        return section.BuildModelAsync(Context(StandardItem(), variantIdentifier), CancellationToken.None);
    }

    private static string Value(StatisticsModel model, string label) => model.Tiles.Single(tile => tile.Label == label).Value;

    private static MarketplaceComparisonRowReadModel Bid(string name, decimal bid, PriceFreshness freshness) =>
        Row(name, 31m) with { HighestBuyOrderPrice = Price(bid, name), Freshness = freshness };

    [Fact]
    public async Task Every_known_number_is_there_with_a_methodology_link_and_an_unknown_one_is_left_out()
    {
        var model = await BuildAsync(VariantPage(StandardItem(), 2, IndexState.NoIndex));

        Assert.Equal("Liquidity and volume", model.Heading);
        Assert.Equal(["Lowest ask", "Listings", "Liquidity score", "Marketplaces tracked"], model.Tiles.Select(tile => tile.Label));
        Assert.All(model.Tiles, tile => Assert.StartsWith("/methodology/", tile.MethodologyPath, StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_values_come_from_the_read_models()
    {
        var page = VariantPage(StandardItem(), 2, IndexState.NoIndex, Bid("Skinport", 29.50m, PriceFreshness.Current), Bid("DMarket", 30m, PriceFreshness.Stale)) with
        {
            SpreadPercent = 5.4m,
            Statistics = [new(7, 32m, 31m, 31.5m, null, true), new(30, 33.10m, 28.40m, 30m, null, true)],
        };

        var model = await BuildAsync(page);

        Assert.Equal("$31.20", Value(model, "Lowest ask"));
        Assert.Equal("$29.50", Value(model, "Highest bid"));
        Assert.Equal("5.4%", Value(model, "Spread"));
        Assert.Null(model.Tiles.Single(tile => tile.Label == "Spread").Note);
        Assert.Equal("$33.10", Value(model, "30 day high"));
        Assert.Equal("$28.40", Value(model, "30 day low"));
        Assert.Equal("1,200", Value(model, "Listings"));
        Assert.Equal("70", Value(model, "Liquidity score"));
        Assert.Equal("Medium", model.Tiles.Single(tile => tile.Label == "Liquidity score").Note);
        Assert.Equal("4", Value(model, "Marketplaces tracked"));
    }

    [Fact]
    public async Task A_variant_without_a_price_has_no_numbers_section()
    {
        Assert.Null(await BuildModelAsync(VariantPage(StandardItem(), 3, IndexState.NoIndex), variantIdentifier: 3));
    }

    [Fact]
    public async Task A_negative_spread_is_shown_as_it_is_and_named_a_crossed_market()
    {
        var model = await BuildAsync(VariantPage(StandardItem(), 2, IndexState.NoIndex) with { SpreadPercent = -2m });

        Assert.Equal("\u22122.0%", Value(model, "Spread"));
        Assert.Equal("Crossed market", model.Tiles.Single(tile => tile.Label == "Spread").Note);
    }

    [Fact]
    public async Task An_item_without_a_variant_has_no_tiles()
    {
        var section = new StatisticsSection(
            new FakeVariantPageQuery(null),
            DisplayFormatterFactory.Create(),
            Localizer<StatisticsSection>(),
            Options.Create(new ItemPriceHistoryOptions()));
        var context = new ItemPageContext(MakeItem(), null, false, null, ChartRange.NinetyDays);

        Assert.Null(await section.BuildModelAsync(context, CancellationToken.None));
    }
}
