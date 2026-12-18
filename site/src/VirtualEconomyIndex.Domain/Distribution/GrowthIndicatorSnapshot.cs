namespace VirtualEconomyIndex.Domain.Distribution;

/// <summary>One indicator of the weekly growth dashboard (data model section 2.8). It has no identifier and no creation time.</summary>
public sealed class GrowthIndicatorSnapshot
{
    public DateOnly WeekStartDate { get; set; }
    public string IndicatorKey { get; set; } = string.Empty;
    public decimal? Value { get; set; }
    public decimal? TargetValue { get; set; }
    public GrowthIndicatorSourceName SourceName { get; set; }
    public GrowthReviewSignal ReviewSignal { get; set; }
}
