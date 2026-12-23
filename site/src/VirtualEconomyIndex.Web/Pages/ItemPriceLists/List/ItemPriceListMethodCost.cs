using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>What one item costs with one training method, from the first level up to a level.</summary>
/// <param name="MethodName">The method as the page of the list names it.</param>
/// <param name="Item">The item and its price.</param>
/// <param name="Level">The level it leads to.</param>
/// <param name="Units">How many of the item that takes.</param>
/// <param name="Cost">What those and their materials cost.</param>
/// <param name="Hours">How long that takes at least; null when the speed of the method is not known.</param>
public sealed record ItemPriceListMethodCost(string MethodName, ItemPriceListRowReadModel Item, int Level, decimal Units, decimal Cost, decimal? Hours);
