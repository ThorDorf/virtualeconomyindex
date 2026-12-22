namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>Something that is used up beside the item itself, such as runes.</summary>
public sealed class ItemPriceListMaterial
{
    /// <summary>The name in the catalogue.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The number in one set of materials.</summary>
    public int Quantity { get; set; }
}
