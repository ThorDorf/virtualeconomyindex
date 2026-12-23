using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceBrackets;

/// <summary>What a list holds.</summary>
public sealed class ItemPriceBracketDefinition
{
    /// <summary>The place of the list among the others of the game.</summary>
    public int SortOrder { get; set; }

    /// <summary>The path of the item list the items come from, such as <c>rifles/ak-47</c>.</summary>
    [Required]
    public string CategoryPath { get; set; } = string.Empty;

    /// <summary>The budget in whole United States dollars: the list starts with the best that fits it. Null lists the cheapest items.</summary>
    [Range(1, 1000000)]
    public int? MaximumPrice { get; set; }

    /// <summary>Whether the start page of the game shows the list.</summary>
    public bool IsOnGamePage { get; set; }
}
