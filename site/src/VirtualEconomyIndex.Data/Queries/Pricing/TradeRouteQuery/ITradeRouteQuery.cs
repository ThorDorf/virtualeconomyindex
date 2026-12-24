#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>Finds the items of a game that can be bought in one of its markets and sold for more in another.</summary>
public interface ITradeRouteQuery
{
    /// <summary>The best route of each item, largest profit per piece first; empty when nothing pays or the game does not exist.</summary>
    /// <param name="gameSlug">The slug of the game.</param>
    /// <param name="saleTaxPercent">What the game takes from the seller, in percent of the price.</param>
    /// <param name="minimumQuantity">The pieces that must be for sale in the first market.</param>
    /// <param name="rules">How a trip sells and which prices count.</param>
    /// <param name="count">The largest number of items returned.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    Task<IReadOnlyList<TradeRouteReadModel>> GetBestAsync(
        string gameSlug, decimal saleTaxPercent, int minimumQuantity, TradeRouteRules rules, int count, CancellationToken cancellationToken);
}
