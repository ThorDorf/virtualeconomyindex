namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The most valuable items of every top-level category of a game, such as the best cards of every set.</summary>
public interface ICategoryHighlightsQuery
{
    /// <summary>
    /// Up to <paramref name="itemsPerCategory"/> items by category path, the highest reference price first, for the categories named in
    /// <paramref name="categoryPaths"/>. A category without a priced item is left out. Cached.
    /// </summary>
    Task<IReadOnlyDictionary<string, IReadOnlyList<CategoryHighlightReadModel>>> GetAsync(
        string gameSlug,
        IReadOnlyList<string> categoryPaths,
        int itemsPerCategory,
        CancellationToken cancellationToken);
}

/// <summary>One of the most valuable items of a category.</summary>
public sealed record CategoryHighlightReadModel(string Name, string Slug, string? AttributesJson, decimal Price, string? ImageSourceUrl = null);
