namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Reads the most expensive item of every category of a game.</summary>
public interface IDearestItemQuery
{
    /// <summary>One item per category path that has a priced item with a page; a parent category includes the items of its children.</summary>
    Task<IReadOnlyDictionary<string, DearestItemReadModel>> GetAsync(short gameIdentifier, CancellationToken cancellationToken);
}

/// <summary>The most expensive item of a category and its price in the currency the prices of the game are stored in.</summary>
public sealed record DearestItemReadModel(string Name, decimal Price);
