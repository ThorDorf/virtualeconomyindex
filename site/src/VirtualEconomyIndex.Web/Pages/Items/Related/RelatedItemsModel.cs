using VirtualEconomyIndex.Web.Components.ItemGrid;

namespace VirtualEconomyIndex.Web.Pages.Items.Related;

/// <summary>The model of <c>_RelatedItems.cshtml</c>.</summary>
public sealed record RelatedItemsModel(string GameSlug, string Heading, IReadOnlyList<RelatedItemsGroup> Groups);

/// <summary>One group of related items under its own heading.</summary>
public sealed record RelatedItemsGroup(string Heading, IReadOnlyList<ItemGridEntry> Items)
{
    /// <summary>False when no item has a picture: a quiet table then takes the place of the cards.</summary>
    public bool HasPictures => Items.Any(item => !string.IsNullOrWhiteSpace(item.ImageKey));
}
