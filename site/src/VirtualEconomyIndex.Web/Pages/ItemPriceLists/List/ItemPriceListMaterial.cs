namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>A number of one item that a training method uses up or makes.</summary>
public sealed class ItemPriceListMaterial
{
    /// <summary>The name in the catalogue.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The number each time; three doses of a potion are 0.75 of one with four.</summary>
    public decimal Quantity { get; set; }
}
