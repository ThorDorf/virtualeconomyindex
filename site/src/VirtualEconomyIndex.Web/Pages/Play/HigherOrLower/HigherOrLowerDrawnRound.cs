using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <param name="PriceDate">The day whose prices the items carry.</param>
/// <param name="Items">The items in playing order, one more than there are questions.</param>
/// <param name="HasClosingPrices">False for the round of a day that is not over: its prices are those of one hour of that day.</param>
public sealed record HigherOrLowerDrawnRound(DateOnly PriceDate, IReadOnlyList<HigherOrLowerItemReadModel> Items, bool HasClosingPrices = true);
