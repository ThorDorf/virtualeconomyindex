namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.Spells;

/// <summary>A point of a line with its text, such as "1.0M, Dec 2025"; its place in percent from the left and from the top.</summary>
public sealed record SpellCostMark(string Text, decimal Left, decimal Top);
