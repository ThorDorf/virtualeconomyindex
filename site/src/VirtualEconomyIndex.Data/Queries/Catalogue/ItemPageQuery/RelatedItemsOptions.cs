namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// The <c>RelatedItems</c> configuration section: which games relate items by the words of their names. A game that is not listed
/// relates items by collection, category and price only.
/// </summary>
public sealed class RelatedItemsOptions
{
    public const string SectionName = "RelatedItems";

    /// <summary>A word that starts in more names of the game than this says nothing about an item, such as "potion" or "Prime".</summary>
    public int MaximumItemsPerWord { get; set; } = 150;

    /// <summary>The games that relate items by name, by slug.</summary>
    public Dictionary<string, RelatedItemsGameOptions> Games { get; } = new(StringComparer.Ordinal);

    public bool IsValid() => MaximumItemsPerWord > 0;
}
