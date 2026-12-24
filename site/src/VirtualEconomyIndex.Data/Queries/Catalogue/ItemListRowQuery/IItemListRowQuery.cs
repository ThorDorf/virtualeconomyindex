namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Reads what the filters of an item list need to know of every item in it, so a page can show only choices that have results.</summary>
public interface IItemListRowQuery
{
    /// <summary>
    /// Every item of the category and the categories below it, without order. Cached. The prices of
    /// <paramref name="variantSlugs"/>, such as the five wears, are read too; an empty list reads the default variant alone.
    /// </summary>
    Task<IReadOnlyList<ItemListRowReadModel>> GetAsync(
        string gameSlug,
        string categoryPath,
        IReadOnlyList<string> variantSlugs,
        CancellationToken cancellationToken);

    /// <summary>
    /// The top-level categories of the game that hold a priced item in themselves or below, each with the picture of its dearest
    /// item, dearest first. Cached.
    /// </summary>
    Task<IReadOnlyList<ItemListGroupReadModel>> GetGroupsAsync(string gameSlug, int maximumCount, CancellationToken cancellationToken);

    /// <summary>The picture addresses (<c>items.image_source_url</c>) of a few items; an item without a picture is left out.</summary>
    Task<IReadOnlyDictionary<int, string>> GetPicturesAsync(IReadOnlyCollection<int> itemIdentifiers, CancellationToken cancellationToken);
}

/// <summary>A top-level category and the picture of its dearest item.</summary>
public sealed record ItemListGroupReadModel(string CategoryPath, string CategoryName, string? ImageSourceUrl);
