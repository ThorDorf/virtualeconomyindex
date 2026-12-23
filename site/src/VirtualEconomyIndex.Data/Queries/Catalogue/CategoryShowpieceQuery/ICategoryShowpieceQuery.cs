namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Reads the dearest item of every top-level category of a game.</summary>
public interface ICategoryShowpieceQuery
{
    /// <summary>At most one item per top-level category, dearest first; empty when the game does not exist.</summary>
    /// <param name="gameSlug">The slug of the game.</param>
    /// <param name="minimumTradedDays">
    /// The days with trades an item needs in the last 30, for a game whose exchange publishes its trades: there the highest
    /// offers are jokes such as 999,999,999 for an ordinary sword. Null when the game has no trades to check against.
    /// </param>
    /// <param name="cancellationToken">Cancels the read.</param>
    Task<IReadOnlyList<CategoryShowpieceReadModel>> GetAsync(string gameSlug, int? minimumTradedDays, CancellationToken cancellationToken);
}
