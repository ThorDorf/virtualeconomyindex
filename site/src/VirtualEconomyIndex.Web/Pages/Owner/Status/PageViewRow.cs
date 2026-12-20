namespace VirtualEconomyIndex.Web.Pages.Owner.Status;

/// <summary>Counted page views of one day.</summary>
public sealed record PageViewRow(DateOnly Date, long Count);
