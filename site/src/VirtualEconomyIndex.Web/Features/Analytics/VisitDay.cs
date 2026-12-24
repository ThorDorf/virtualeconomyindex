namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>The estimated visits of one day.</summary>
public sealed record VisitDay(DateOnly Date, long Visits);
