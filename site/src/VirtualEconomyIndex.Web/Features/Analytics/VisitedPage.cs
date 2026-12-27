namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>How often one page was opened.</summary>
public sealed record VisitedPage(string Path, long Count);
