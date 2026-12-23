namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>One way to train the skill of a list, compared with the others by what the highest level costs.</summary>
public sealed class ItemPriceListMethod
{
    /// <summary>The place of the method among the columns and the explanations.</summary>
    public int SortOrder { get; set; }

    /// <summary>The page the figures of the method were read on.</summary>
    public string SourceUrl { get; set; } = string.Empty;

    /// <summary>What the experience of the items of the list is multiplied by; used only without groups.</summary>
    public decimal ExperienceMultiplier { get; set; } = 1m;

    /// <summary>How many items one hour takes at most, with every item used by hand; zero when it was not looked up.</summary>
    public int UnitsPerHour { get; set; }

    /// <summary>Items with their own experience or materials; empty when the method uses the items of the list with nothing added.</summary>
    public IList<ItemPriceListMethodGroup> Groups { get; } = [];

    /// <summary>What is made with the method. A list with recipes compares those, and needs neither groups nor a multiplier.</summary>
    public IList<ItemPriceListRecipe> Recipes { get; } = [];
}
