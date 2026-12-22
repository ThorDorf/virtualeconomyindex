namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// The <c>RelatedItems</c> configuration section: which games relate items by the words of their names. A game that is not listed
/// relates items by collection, category and price only.
/// </summary>
public sealed class RelatedItemsOptions
{
    public const string SectionName = "RelatedItems";

    /// <summary>
    /// A word in more than this percentage of the names of a game says nothing about an item, such as "potion" or "Strange".
    /// </summary>
    public decimal CommonWordPercent { get; set; } = 1m;

    /// <summary>A word in no more names than this is never common, so a game with few items has related items too.</summary>
    public int CommonWordMinimumItems { get; set; } = 12;

    /// <summary>The games that relate items by name, by slug.</summary>
    public Dictionary<string, RelatedItemsGameOptions> Games { get; } = new(StringComparer.Ordinal);

    public bool IsValid() => CommonWordPercent is >= 0m and <= 100m && CommonWordMinimumItems > 0;

    /// <summary>The largest number of names a word may be in, in a game of <paramref name="itemCount"/> items.</summary>
    internal decimal MaximumItemsPerWord(int itemCount) => Math.Max(CommonWordMinimumItems, itemCount * CommonWordPercent / 100m);
}
