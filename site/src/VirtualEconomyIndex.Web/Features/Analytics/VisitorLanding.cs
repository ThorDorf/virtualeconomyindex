namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>Visits from one source that began on one page.</summary>
public sealed record VisitorLanding(string Source, string Path, long Count);
