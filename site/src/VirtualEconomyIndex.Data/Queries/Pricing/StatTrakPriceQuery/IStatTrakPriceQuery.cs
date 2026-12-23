#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>What the StatTrak version of an item costs next to the version without it, in the same exterior.</summary>
public interface IStatTrakPriceQuery
{
    /// <summary>
    /// Every pair whose two prices each come from at least <paramref name="minimumMarketplaceCount"/> marketplaces, the most expensive
    /// item first. Empty when the game has none.
    /// </summary>
    Task<IReadOnlyList<StatTrakPriceReadModel>> GetAsync(string gameSlug, int minimumMarketplaceCount, CancellationToken cancellationToken);
}
