using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <summary>One of the two items of a question.</summary>
/// <param name="Item">The item.</param>
/// <param name="Name">The name of the item with its variant.</param>
/// <param name="PriceText">The source of the price when it is shown, otherwise the text that stands in its place.</param>
/// <param name="ShowPrice">False for the item whose price is asked for: neither its price nor its page link may be in the HTML.</param>
public sealed record HigherOrLowerCard(HigherOrLowerItemReadModel Item, string Name, string PriceText, bool ShowPrice);
