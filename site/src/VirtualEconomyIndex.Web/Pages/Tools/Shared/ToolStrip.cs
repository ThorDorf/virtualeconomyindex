using VirtualEconomyIndex.Web.Components.ChoiceControl;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>The strip of pictures a visitor chooses from, printed by <c>_ToolStrip.cshtml</c>.</summary>
/// <param name="Label">What the strip chooses, such as "Tap a skin to add it".</param>
/// <param name="Items">The items, in the order they are shown.</param>
/// <param name="Groups">The groups of items in words, such as "Rifles"; empty for none.</param>
/// <param name="Search">The search field, or null for a short strip that needs none.</param>
/// <param name="ListKey">Names the list; the strip keeps its place while this stays the same.</param>
/// <param name="Kinds">A second choice beside the groups, such as "StatTrak"; null for none.</param>
public sealed record ToolStrip(
    string Label,
    IReadOnlyList<ToolStripItem> Items,
    IReadOnlyList<ChoiceItem> Groups,
    ToolStripSearch? Search,
    string ListKey,
    IReadOnlyList<ChoiceItem>? Kinds = null);

/// <summary>One item: a link to the same tool with this item chosen, or to the page of the item.</summary>
/// <param name="Key">Names the item within the strip.</param>
/// <param name="Name">The item name.</param>
/// <param name="Url">The query string of the tool, or the path of the item page.</param>
/// <param name="ImageKey">The picture of the item.</param>
/// <param name="PriceText">The price as printed, or null.</param>
/// <param name="IsCurrent">Whether the item is chosen now.</param>
/// <param name="Detail">A few words below the price, such as the chance to get it, or null.</param>
/// <param name="Gain">What it wins or loses, in its colour, or null.</param>
/// <param name="Chance">How likely it is to come out, or null.</param>
public sealed record ToolStripItem(string Key, string Name, string Url, string? ImageKey, string? PriceText, bool IsCurrent = false, string? Detail = null, ToolFact? Gain = null, ToolChance? Chance = null);

/// <summary>How likely a result is.</summary>
/// <param name="Percent">The chance, 0 to 100.</param>
/// <param name="Text">The chance as printed.</param>
public sealed record ToolChance(decimal Percent, string Text);

/// <summary>The search field of a strip.</summary>
/// <param name="Label">What it finds, such as "Find a skin".</param>
/// <param name="Text">The current text.</param>
/// <param name="KeptFields">The fields of the address that a search keeps.</param>
public sealed record ToolStripSearch(string Label, string? Text, IReadOnlyList<KeyValuePair<string, string>> KeptFields)
{
    /// <summary>The query string name of the search text.</summary>
    public const string FieldName = "q";

    /// <summary>The longest search text.</summary>
    public const int MaximumLength = 80;
}
