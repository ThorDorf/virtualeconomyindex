using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.PriceChart;

namespace VirtualEconomyIndex.Web.Features.Content.ChartShortCodes;

/// <summary>
/// A chart inside an editorial page, with every range a visitor may open. The resolved article is cached for all visitors, so the
/// range of the address is chosen when the page is printed and never in the resolver.
/// </summary>
/// <param name="DefaultRange">The range shown when the address names none.</param>
/// <param name="Charts">The open ranges.</param>
public sealed record ChartBlockViewModel(ChartRange DefaultRange, IReadOnlyList<ChartBlockChart> Charts)
{
    /// <summary>The chart of the <c>range</c> query value; the default for no value, an unknown one and a locked range.</summary>
    public ChartBlockChart Select(string? rangeValue) =>
        Charts.FirstOrDefault(chart => string.Equals(ChartRangeLinks.Value(chart.Range), rangeValue, StringComparison.Ordinal))
        ?? Charts.Single(chart => chart.Range == DefaultRange);
}
