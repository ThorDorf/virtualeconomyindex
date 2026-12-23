namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>One price list: named items, or the most traded items of the game when no item is named.</summary>
public sealed class ItemPriceListDefinition
{
    /// <summary>The place of the list among the links to the other lists.</summary>
    public int SortOrder { get; set; }

    /// <summary>The file name of our own drawing that stands for the list on the start page of the game, such as <c>bone-neutral</c>.</summary>
    public string? Drawing { get; set; }

    /// <summary>What the experience of an item is multiplied by in the training method the list describes.</summary>
    public decimal ExperienceMultiplier { get; set; } = 1m;

    public IList<ItemPriceListItem> Items { get; } = [];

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
