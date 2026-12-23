using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceBrackets;

/// <summary>The items of a list in their order; every item has a price.</summary>
/// <param name="Game">The game.</param>
/// <param name="Category">The weapon or category.</param>
/// <param name="Definition">What the list holds.</param>
/// <param name="Items">The items, the first one the best for the budget or the cheapest.</param>
/// <param name="TotalCount">All items that fit the budget, more than are listed.</param>
public sealed record ItemPriceBracketContent(
    ItemListGameReadModel Game, ItemListCategoryReadModel Category, ItemPriceBracketDefinition Definition, IReadOnlyList<ItemListItemReadModel> Items, int TotalCount);
