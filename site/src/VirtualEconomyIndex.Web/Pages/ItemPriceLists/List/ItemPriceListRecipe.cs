namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>Something that is made to train a skill: what goes in, and what is sold afterwards.</summary>
public sealed class ItemPriceListRecipe
{
    /// <summary>The name on the page. It is not called Name, because every name in the lists is an item of the catalogue.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>The experience of making it once.</summary>
    public decimal Experience { get; set; }

    /// <summary>The level of the skill it needs.</summary>
    public int RequiredLevel { get; set; }

    /// <summary>Gold paid each time beside the materials, such as the wage of a servant.</summary>
    public decimal Coins { get; set; }

    /// <summary>What goes in; the first one is named as what to buy.</summary>
    public IList<ItemPriceListMaterial> Materials { get; } = [];

    /// <summary>What is sold afterwards, or null when nothing is left to sell.</summary>
    public ItemPriceListMaterial? Product { get; set; }

    /// <summary>Everything a price is needed for: the materials and the product.</summary>
    public IEnumerable<ItemPriceListMaterial> Parts => Product is null ? Materials : Materials.Append(Product);
}
