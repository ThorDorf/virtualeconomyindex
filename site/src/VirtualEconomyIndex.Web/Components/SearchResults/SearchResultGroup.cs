namespace VirtualEconomyIndex.Web.Components.SearchResults;

/// <summary>One type tab: how many results it holds and the URL that shows only those.</summary>
public sealed record SearchResultGroup(string Type, string Label, int Count, string Url);
