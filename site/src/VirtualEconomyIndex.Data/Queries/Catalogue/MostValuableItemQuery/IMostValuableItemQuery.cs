namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The item with the highest price in every top-level category of a game.</summary>
public interface IMostValuableItemQuery
{
    /// <summary>One entry per top-level category with a priced item whose page is served, by category path. Empty for an unknown game.</summary>
    Task<IReadOnlyDictionary<string, MostValuableItemReadModel>> GetAsync(string gameSlug, CancellationToken cancellationToken);
}
