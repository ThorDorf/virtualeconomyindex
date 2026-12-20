namespace VirtualEconomyIndex.Web.Pages.Tools.Shared.ItemSuggestions;

/// <summary>One entry of the suggestions list. The JSON names are <c>slug</c>, <c>name</c> and <c>kind</c>.</summary>
public sealed record ToolItemSuggestion(string Slug, string Name, string Kind);
