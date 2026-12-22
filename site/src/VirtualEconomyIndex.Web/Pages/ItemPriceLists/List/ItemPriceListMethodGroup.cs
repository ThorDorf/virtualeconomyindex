namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>Items that need the same materials in a training method.</summary>
public sealed class ItemPriceListMethodGroup
{
    /// <summary>What the experience of the items is multiplied by.</summary>
    public decimal ExperienceMultiplier { get; set; } = 1m;

    /// <summary>The experience, before the multiplier, that one set of materials is enough for; null when every item needs its own set.</summary>
    public decimal? ExperiencePerMaterialSet { get; set; }

    /// <summary>The level of another skill the items need, or null.</summary>
    public int? RequiredLevel { get; set; }

    public IList<ItemPriceListItem> Items { get; } = [];

    public IList<ItemPriceListMaterial> Materials { get; } = [];
}
