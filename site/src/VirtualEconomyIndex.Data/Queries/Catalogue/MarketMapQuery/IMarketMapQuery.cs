namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Reads the items of a game with the highest listed value, for a map of the market.</summary>
public interface IMarketMapQuery
{
    /// <summary>At most <paramref name="maximumItemCount"/> items by descending listed value; empty when the game does not exist or has no prices.</summary>
    Task<IReadOnlyList<MarketMapItemReadModel>> GetAsync(string gameSlug, int maximumItemCount, CancellationToken cancellationToken);
}
