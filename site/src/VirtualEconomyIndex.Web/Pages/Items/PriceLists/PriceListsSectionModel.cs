using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;

namespace VirtualEconomyIndex.Web.Pages.Items.PriceLists;

/// <summary>The model of <c>_PriceLists.cshtml</c>.</summary>
/// <param name="Heading">The name of the list the items come from.</param>
/// <param name="Note">What the lines and the changes of <paramref name="Items"/> cover.</param>
/// <param name="Items">The items of that list that move the most value, each with its year.</param>
/// <param name="ListsLabel">The accessible name of <paramref name="Lists"/>.</param>
/// <param name="Lists">Every list of the game, the list of the item first.</param>
public sealed record PriceListsSectionModel(
    string Heading,
    string Note,
    IReadOnlyList<ItemGraphTileContent> Items,
    string ListsLabel,
    IReadOnlyList<ChoiceItem> Lists);
