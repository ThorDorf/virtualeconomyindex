namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.Spells;

/// <summary>A spell as printed.</summary>
/// <param name="Name">The spell.</param>
/// <param name="Runes">The runes of one cast, such as "4 death, 2 blood, 6 water".</param>
/// <param name="Hour">The cost of an hour, such as "1.6M".</param>
/// <param name="HourYearAgo">The same a year earlier.</param>
/// <param name="Cast">The cost of one cast.</param>
/// <param name="Change">The change over the year, such as "+57%".</param>
public sealed record SpellCostRow(string Name, string Runes, string Hour, string HourYearAgo, string Cast, string Change);
