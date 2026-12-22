using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Home.Shell;

namespace VirtualEconomyIndex.Web.Tests.Pages.Games.Hub;

public sealed class IndexChartDataFactoryTests
{
    [Fact]
    public async Task The_daily_values_of_the_range_become_points_a_summary_and_the_series_address()
    {
        var values = new FakeIndexValuesQuery(pointCount: 5);

        var data = await CreateAsync(values, ChartRange.ThirtyDays);

        Assert.Equal(5, data.Points.Count);
        Assert.Equal(1004m, data.Points[^1].Value);
        Assert.Equal(ChartRange.ThirtyDays, data.Range);
        Assert.Contains("1,004.00", data.Summary, StringComparison.Ordinal);
        Assert.Equal("/data/chart-series/indexes/sample-index.json?range=30-days", data.SeriesUrl);
        Assert.Equal((short)9, values.RequestedIdentifier);
        Assert.Equal(IndexValueGranularity.Daily, values.RequestedGranularity);
        Assert.InRange((values.RequestedToUtc!.Value - values.RequestedFromUtc!.Value).TotalDays, 29, 31);
    }

    [Fact]
    public async Task One_point_gives_no_summary()
    {
        var data = await CreateAsync(new FakeIndexValuesQuery(pointCount: 1), ChartRange.NinetyDays);

        Assert.Empty(data.Summary);
    }

    [Theory]
    [InlineData(ChartRange.OneYear)]
    [InlineData(ChartRange.All)]
    public async Task A_locked_range_is_never_read(ChartRange range)
    {
        var values = new FakeIndexValuesQuery();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => CreateAsync(values, range));

        Assert.Null(values.RequestedIdentifier);
        Assert.Contains(range, IndexChartDataFactory.LockedRanges);
    }

    private static async Task<IndexChartData> CreateAsync(FakeIndexValuesQuery values, ChartRange range)
    {
        using var host = new HostingWebApplicationFactory();
        using var scope = host.Services.CreateScope();
        var factory = new IndexChartDataFactory(
            values,
            scope.ServiceProvider.GetRequiredService<ChartSummaryBuilder>(),
            scope.ServiceProvider.GetRequiredService<IDisplayFormatter>(),
            new KeyLocalizer<IndexChartDataFactory>(),
            TimeProvider.System);
        return await factory.CreateAsync(9, HubSamples.IndexSlug, "Sample Index", range, ChartUnit.IndexPoints, CancellationToken.None);
    }
}
