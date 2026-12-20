using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Components.PriceChart;

/// <summary>One range link of the chart header (design document section 4.2).</summary>
/// <param name="Range">The range the link selects.</param>
/// <param name="Value">The query-string value of the range (decision PROD-8): <c>7-days</c>, <c>30-days</c>, <c>90-days</c>, <c>1-year</c> or <c>all</c>.</param>
/// <param name="Url">The target: the current page with the range and the fragment <c>#chart</c>, or the pricing page for a locked range.</param>
/// <param name="IsLocked">True when the range is part of Plus; the link then goes to the pricing page and carries no data.</param>
/// <param name="IsCurrent">True for the range being shown.</param>
public sealed record ChartRangeLink(ChartRange Range, string Value, string Url, bool IsLocked, bool IsCurrent);
