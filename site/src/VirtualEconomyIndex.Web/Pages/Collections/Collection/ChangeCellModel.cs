namespace VirtualEconomyIndex.Web.Pages.Collections.Collection;

/// <summary>The 30-day change of an item row; a record, so that a missing change is still a partial model.</summary>
public sealed record ChangeCellModel(decimal? ChangePercent);
