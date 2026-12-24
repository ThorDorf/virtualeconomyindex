namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>How one game relates items by name (see <see cref="RelatedItemsOptions"/>).</summary>
public sealed class RelatedItemsGameOptions
{
    /// <summary>False for a game whose categories are so large that another item of the same one is no better than any other.</summary>
    public bool SameCategory { get; set; } = true;

    /// <summary>False for a game whose item names are jokes and moods, so that a shared word says nothing about the items.</summary>
    public bool SimilarNames { get; set; } = true;

    /// <summary>Paths of categories whose items are not related by name, because their pages already list what belongs together.</summary>
    public IReadOnlyList<string> CategoriesWithoutSimilarNames { get; set; } = [];
}
