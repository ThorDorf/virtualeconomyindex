namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>One choice of a filter: its value in the address, its text and, for a rarity, its colour.</summary>
public sealed record ItemListFilterValue(string Value, string Label, string? ColourHex = null);
