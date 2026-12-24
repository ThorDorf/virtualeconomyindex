#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>Finds the items of a game that cost more on one marketplace than on another at the same time.</summary>
public interface IPriceGapQuery
{
    /// <summary>The largest gaps in money, largest first; empty lists when the game does not exist or has fewer than two marketplaces for real money.</summary>
    Task<PriceGapsReadModel> GetAsync(string gameSlug, PriceGapRules rules, CancellationToken cancellationToken);
}
