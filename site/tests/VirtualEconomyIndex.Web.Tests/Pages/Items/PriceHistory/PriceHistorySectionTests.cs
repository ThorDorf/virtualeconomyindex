using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Features.PublicData.ChartSeries;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Items.PriceHistory;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;
using static VirtualEconomyIndex.Web.Tests.Pages.Items.Variant.VariantTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.PriceHistory;

public sealed class PriceHistorySectionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 14, 5, 0, TimeSpan.Zero);

    private static PriceHistorySection Create(FakePriceHistoryQuery history, IndexState variantState = IndexState.NoIndex) => new(
        history,
        new FakeVariantPageQuery(VariantPage(StandardItem(), 2, variantState)),
        DisplayFormatterFactory.Create(),
        Localizer<PriceHistorySection>(),
        Options.Create(new ChartSeriesOptions { MaximumDays = 90 }),
        new FakeTimeProvider(Now));

    private static async Task<PriceHistoryModel> BuildAsync(
        PriceHistorySection section,
        ChartRange range = ChartRange.NinetyDays,
        bool isVariantPage = false)
    {
        var context = Context(StandardItem(), 2, isVariantPage) with { Range = range };
        return Assert.IsType<PriceHistoryModel>(await section.BuildModelAsync(context, CancellationToken.None));
    }

    [Theory]
    [InlineData(ChartRange.SevenDays, 7)]
    [InlineData(ChartRange.ThirtyDays, 30)]
    [InlineData(ChartRange.NinetyDays, 90)]
    public async Task The_daily_reference_closes_of_the_selected_variant_are_read_for_the_range(ChartRange range, int days)
    {
        var history = new FakePriceHistoryQuery(Point(1, 30m), Point(0, 31.20m, carriedForward: true));

        var model = await BuildAsync(Create(history), range);

        var call = Assert.Single(history.Calls);
        Assert.Equal((2, (short?)null, PriceHistoryGranularity.Daily), (call.Variant, call.Marketplace, call.Granularity));
        Assert.Equal(Now.UtcDateTime.Date.AddDays(-days), call.FromUtc);
        Assert.Equal(Now.UtcDateTime, call.ToUtc);
        Assert.Equal(range, model.Range);
        Assert.Equal([30m, 31.20m], model.Series.Select(point => point.Value));
        Assert.True(model.Series[1].CarriedForward);
    }

    [Fact]
    public async Task The_title_and_summary_name_the_variant_and_the_dates_and_the_paid_ranges_are_locked()
    {
        var model = await BuildAsync(Create(new FakePriceHistoryQuery(Point(1, 30m), Point(0, 31.20m))));

        Assert.Equal("Price history", model.Title);
        Assert.Equal("AK-47 | Redline (Field-Tested) price history from 15 Dec 2026 to 16 Dec 2026", model.Summary);
        Assert.Equal([ChartRange.OneYear, ChartRange.All], model.LockedRanges);
    }

    [Fact]
    public async Task A_point_older_than_the_range_is_never_in_the_series()
    {
        var model = await BuildAsync(Create(new FakePriceHistoryQuery(Point(200, 10m), Point(1, 30m), Point(0, 31m))));

        Assert.Equal([30m, 31m], model.Series.Select(point => point.Value));
    }

    [Fact]
    public async Task Fewer_than_two_points_leave_the_empty_state_of_the_component()
    {
        var model = await BuildAsync(Create(new FakePriceHistoryQuery(Point(0, 31m))));

        Assert.Single(model.Series);
        Assert.Empty(model.Summary);
    }

    [Fact]
    public async Task The_series_address_is_the_item_route_of_the_endpoint()
    {
        var history = new FakePriceHistoryQuery(Point(1, 30m), Point(0, 31m));

        Assert.Equal("/data/chart-series/cs2/items/ak-47-redline/field-tested.json", (await BuildAsync(Create(history))).SeriesUrl);
        Assert.Equal(
            "/data/chart-series/cs2/items/ak-47-redline/field-tested.json?range=7-days",
            (await BuildAsync(Create(history), ChartRange.SevenDays)).SeriesUrl);
    }

    [Fact]
    public async Task A_hidden_variant_page_has_no_series_address_because_the_endpoint_would_answer_404()
    {
        var model = await BuildAsync(Create(new FakePriceHistoryQuery(Point(1, 30m), Point(0, 31m)), IndexState.Hidden));

        Assert.Null(model.SeriesUrl);
        Assert.Equal(2, model.Series.Count);
    }

    [Fact]
    public async Task Imported_days_are_marked_and_named_with_their_source()
    {
        var model = await BuildAsync(Create(new FakePriceHistoryQuery(Point(2, 29m) with { IsImported = true }, Point(1, 30m), Point(0, 31m))));

        Assert.Equal([true, false, false], model.Series.Select(point => point.Imported));
        Assert.Equal("Before 15 Dec 2026: sale prices from the Steam Community Market or CSFloat, scaled to our own price.", model.ImportedText);
        Assert.Null((await BuildAsync(Create(new FakePriceHistoryQuery(Point(1, 30m), Point(0, 31m))))).ImportedText);
    }

    [Fact]
    public async Task An_item_without_a_variant_has_no_chart()
    {
        var context = new ItemPageContext(MakeItem(), null, false, null, ChartRange.NinetyDays);

        Assert.Null(await Create(new FakePriceHistoryQuery()).BuildModelAsync(context, CancellationToken.None));
    }

    private static PriceHistoryPointReadModel Point(int daysAgo, decimal close, bool carriedForward = false) =>
        new(Now.UtcDateTime.Date.AddDays(-daysAgo), close, close, close, close, 10, carriedForward);

    private sealed class FakePriceHistoryQuery(params PriceHistoryPointReadModel[] points) : IPriceHistoryQuery
    {
        public List<(int Variant, short? Marketplace, DateTime FromUtc, DateTime ToUtc, PriceHistoryGranularity Granularity)> Calls { get; } = [];

        public Task<PriceHistoryReadModel?> GetAsync(
            int variantIdentifier,
            short? marketplaceIdentifier,
            DateTime fromUtc,
            DateTime toUtc,
            PriceHistoryGranularity granularity,
            CancellationToken cancellationToken)
        {
            Calls.Add((variantIdentifier, marketplaceIdentifier, fromUtc, toUtc, granularity));
            return Task.FromResult<PriceHistoryReadModel?>(new PriceHistoryReadModel(variantIdentifier, marketplaceIdentifier, granularity, points));
        }
    }
}
