using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.TradingCardBinder;

namespace VirtualEconomyIndex.Web.Pages.Items.Related;

/// <summary>The model of <c>_RelatedItems.cshtml</c>.</summary>
public sealed record RelatedItemsModel(string GameSlug, string HeadingWithItems, string HeadingWithoutItems, IReadOnlyList<RelatedItemsGroup> Groups)
{
    public string Heading => Groups.Count == 0 ? HeadingWithoutItems : HeadingWithItems;

    /// <summary>The same model without the items at the given addresses; a group that becomes empty is left out.</summary>
    public RelatedItemsModel Without(IReadOnlySet<string> urls) => this with
    {
        Groups = Groups
            .Select(group => group with
            {
                Items = group.Items.Where(item => item.Url is null || !urls.Contains(item.Url)).ToList(),
                Cards = group.Cards.Where(pocket => pocket.Card.Url is null || !urls.Contains(pocket.Card.Url)).ToList(),
            })
            .Where(group => group.Items.Count > 0)
            .ToList(),
    };
}

/// <summary>One group of related items under its own heading.</summary>
/// <param name="Heading">The heading.</param>
/// <param name="Items">The items.</param>
/// <param name="Cards">The same items as drawn trading cards, or empty when one of them is no card.</param>
public sealed record RelatedItemsGroup(string Heading, IReadOnlyList<ItemGridEntry> Items, IReadOnlyList<TradingCardPocket> Cards);
