using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Tests.Components.PriceChart;

/// <summary>Arguments of the PriceChart view component; the markup is covered by <see cref="PriceChartMarkupTests"/>.</summary>
public sealed class PriceChartViewComponentTests
{
    [Fact]
    public void The_component_accepts_at_most_five_comparison_series()
    {
        Assert.Equal(5, VirtualEconomyIndex.Web.Components.PriceChart.PriceChartViewComponent.MaximumComparisonSeries);
        Assert.Equal(6, SvgChartRenderer.MaximumSeries);
    }
}
