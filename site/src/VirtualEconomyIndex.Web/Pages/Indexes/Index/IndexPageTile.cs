namespace VirtualEconomyIndex.Web.Pages.Indexes.Index;

/// <summary>One statistic tile of the index page; the values are the parameters of <c>StatisticTile</c>.</summary>
public sealed record IndexPageTile(string Label, string Value, string? MethodologyPath = null, string? Note = null);
