namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>A listed item.</summary>
public sealed class ItemPriceListItem
{
    /// <summary>The name in the catalogue.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The experience one unit gives before the multiplier of the list; null when the list is not about training.</summary>
    public decimal? Experience { get; set; }
}
