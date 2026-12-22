namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>One price list: named items, or the most traded items of the game when no item is named.</summary>
public sealed class ItemPriceListDefinition
{
    /// <summary>The place of the list among the links to the other lists.</summary>
    public int SortOrder { get; set; }

    /// <summary>What the experience of an item is multiplied by in the training method the list describes.</summary>
    public decimal ExperienceMultiplier { get; set; } = 1m;

    public IList<ItemPriceListItem> Items { get; } = [];
}
