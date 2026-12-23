using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>Famous items of a game, each on a stage of its own, which open the page of the game and one of its lists.</summary>
public sealed class ItemPriceListShowroom
{
    /// <summary>The list that opens with them.</summary>
    [Required]
    public string ListSlug { get; set; } = string.Empty;

    /// <summary>The items in the order they stand in the row; the first opens the page.</summary>
    [MinLength(2)]
    public IList<string> ItemNames { get; } = [];

    /// <summary>The item their prices are counted in, so that the number can be felt.</summary>
    [Required]
    public string ComparisonItemName { get; set; } = string.Empty;

    /// <summary>How many of that item pay for a year of membership.</summary>
    [Range(1, 1000)]
    public int ComparisonItemsPerYear { get; set; }
}
