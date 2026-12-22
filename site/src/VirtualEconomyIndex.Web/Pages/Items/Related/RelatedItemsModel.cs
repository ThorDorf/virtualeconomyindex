using VirtualEconomyIndex.Web.Components.ItemGrid;

namespace VirtualEconomyIndex.Web.Pages.Items.Related;

/// <summary>The model of <c>_RelatedItems.cshtml</c>.</summary>
public sealed record RelatedItemsModel(string GameSlug, string HeadingWithItems, string HeadingWithoutItems, IReadOnlyList<RelatedItemsGroup> Groups)
{
    public string Heading => Groups.Count == 0 ? HeadingWithoutItems : HeadingWithItems;

    /// <summary>The same model without the items at the given addresses; a group that becomes empty is left out.</summary>
    public RelatedItemsModel Without(IReadOnlySet<string> urls) => this with
    {
        Groups = Groups
            .Select(group => group with { Items = group.Items.Where(item => !urls.Contains(item.Url)).ToList() })
            .Where(group => group.Items.Count > 0)
            .ToList(),
    };
}

/// <summary>One group of related items under its own heading.</summary>
public sealed record RelatedItemsGroup(string Heading, IReadOnlyList<ItemGridEntry> Items)
{
    /// <summary>False when no item has a picture: a quiet table then takes the place of the cards.</summary>
    public bool HasPictures => Items.Any(item => !string.IsNullOrWhiteSpace(item.ImageKey));
}
