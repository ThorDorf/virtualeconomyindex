namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Reads the items of a category that have a colour of their own, such as dyes, with their prices.</summary>
public interface IColourWallQuery
{
    /// <summary>The items with a colour, a price and a served page, dearest first; empty when the game or the category does not exist.</summary>
    Task<IReadOnlyList<ColourWallItemReadModel>> GetAsync(string gameSlug, string categoryPath, CancellationToken cancellationToken);
}
