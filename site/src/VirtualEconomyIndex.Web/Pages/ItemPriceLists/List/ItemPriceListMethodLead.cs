using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>The cheapest method or recipe of a list that does not need a high level, for the opening of the page.</summary>
/// <param name="Title">The recipe, or the method and its item.</param>
/// <param name="RequiredLevel">The level it needs, or null for a method that every level can use.</param>
/// <param name="Cost">What the highest level costs with it; below zero when it earns gold.</param>
/// <param name="SellsProduct">True when the cost is the small difference between two large amounts; its change in percent then says nothing.</param>
/// <param name="Item">The item its button leads to: the product, or the first material when nothing is sold.</param>
/// <param name="Points">That cost on each day of the past year; empty when a price has no such history.</param>
public sealed record ItemPriceListMethodLead(string Title, int? RequiredLevel, decimal Cost, bool SellsProduct, ItemPriceListRowReadModel Item, IReadOnlyList<ChartPoint> Points);
