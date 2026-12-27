namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.Spells;

/// <summary>The kept prices of the runes.</summary>
/// <param name="CollectedAtUtc">When they were requested.</param>
/// <param name="Months">The average guide price of each month, by rune and by the first day of the month; that of the current month covers the days so far.</param>
public sealed record RuneMonths(DateTime CollectedAtUtc, IReadOnlyDictionary<string, IReadOnlyDictionary<DateOnly, decimal>> Months);
