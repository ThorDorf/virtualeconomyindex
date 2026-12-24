using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Components.TradingCardBinder;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Seo.LinkModules;

namespace VirtualEconomyIndex.Web.Pages.Items.Related;

/// <summary>The model of <c>_RelatedItems.cshtml</c>. <c>More</c> holds the related items that stand in no other part of the page, so that each stays linked.</summary>
public sealed record RelatedItemsModel(string GameSlug, string HeadingWithItems, string HeadingWithoutItems, IReadOnlyList<RelatedItemsGroup> Groups, RelatedItemsLadder? Ladder, IReadOnlyList<ChoiceItem> More, string FamousHeading, IReadOnlyList<ItemShelfEntry> Famous)
{
    public string Heading => Ladder is null && Groups.Count == 0 ? HeadingWithoutItems : HeadingWithItems;

    /// <summary>The items that stand beside this one at the top of the page: those of the ladder.</summary>
    public IReadOnlyList<ItemShelfEntry> Shelf => Ladder?.Steps ?? [];
}

/// <summary>The item among its likes, from cheap to expensive.</summary>
/// <param name="Heading">The heading.</param>
/// <param name="Steps">The items by price, this one included.</param>
/// <param name="All">The page with all of them, or null when there is none.</param>
public sealed record RelatedItemsLadder(string Heading, IReadOnlyList<ItemShelfEntry> Steps, LinkModuleEntry? All);

/// <summary>One group of related items under its own heading.</summary>
/// <param name="Heading">The heading.</param>
/// <param name="Items">The items.</param>
/// <param name="Cards">The same items as drawn trading cards, or empty when one of them is no card.</param>
public sealed record RelatedItemsGroup(string Heading, IReadOnlyList<ItemGridEntry> Items, IReadOnlyList<TradingCardPocket> Cards);
