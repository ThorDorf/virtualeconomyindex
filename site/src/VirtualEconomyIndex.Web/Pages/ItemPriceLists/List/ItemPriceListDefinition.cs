using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Web.Components.ItemTint;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>One price list: named items, or the most traded items of the game when no item is named.</summary>
public sealed class ItemPriceListDefinition
{
    /// <summary>The place of the list among the links to the other lists.</summary>
    public int SortOrder { get; set; }

    /// <summary>True when the items stand on tiles in their own colours above the table: for items people know by their looks.</summary>
    public bool HasTiles { get; set; }

    /// <summary>The days of the long price change when they differ from those of the game, for items whose history is shorter.</summary>
    [Range(31, 365)]
    public int? ChangeWindowDays { get; set; }

    /// <summary>The file name of our own drawing that stands for the list on the start page of the game, such as <c>bone-neutral</c>.</summary>
    public string? Drawing { get; set; }

    /// <summary>The colour of the list on its stage and its card: a hue step of the design system. Null takes that of the game.</summary>
    [Range(0, ItemTintColour.HueCount - 1)]
    public int? Tint { get; set; }

    /// <summary>What the experience of an item is multiplied by in the training method the list describes.</summary>
    public decimal ExperienceMultiplier { get; set; } = 1m;

    public IList<ItemPriceListItem> Items { get; } = [];

    /// <summary>True for the most traded items of the game.</summary>
    public bool IsRankedByValue => Items.Count == 0;

    /// <summary>True for a list about training a skill.</summary>
    public bool IsTraining => Methods.Count > 0 || Items.Any(item => item.Experience is > 0m);

    /// <summary>The item the methods are compared with in the text: one that every method for the items of the list can use.</summary>
    public string? MethodExampleItem { get; set; }

    /// <summary>The training methods the page compares, by key; the key is part of the names of their texts. Usually empty.</summary>
    public Dictionary<string, ItemPriceListMethod> Methods { get; } = new(StringComparer.Ordinal);

    /// <summary>True when the page has a row for the item, in the list or in a training method, or uses it in a recipe.</summary>
    public bool Contains(string itemName) => Items
        .Concat(Methods.Values.SelectMany(method => method.Groups).SelectMany(group => group.Items))
        .Select(item => item.Name)
        .Concat(Methods.Values.SelectMany(method => method.Recipes).SelectMany(recipe => recipe.Parts).Select(part => part.Name))
        .Contains(itemName, StringComparer.OrdinalIgnoreCase);
}
