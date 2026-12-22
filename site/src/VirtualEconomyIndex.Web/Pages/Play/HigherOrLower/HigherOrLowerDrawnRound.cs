using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <param name="PriceDate">The day whose closing prices the items carry.</param>
/// <param name="Items">The items in playing order, one more than there are questions.</param>
public sealed record HigherOrLowerDrawnRound(DateOnly PriceDate, IReadOnlyList<HigherOrLowerItemReadModel> Items);
