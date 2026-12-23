namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The two prices of a market with offers and buy orders, for a few named items of one game.</summary>
public interface IBuyOrderPricesQuery
{
    /// <summary>
    /// The named items that have a current price, an offer, a cheaper buy order and a served page, in no particular order.
    /// Empty for an unknown game.
    /// </summary>
    Task<IReadOnlyList<BuyOrderPriceReadModel>> GetAsync(string gameSlug, IReadOnlyCollection<string> itemNames, CancellationToken cancellationToken);
}
