#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The price gaps of a game.</summary>
/// <param name="GameIdentifier">The game, or null when it does not exist.</param>
/// <param name="ComparedCount">The items (each condition of its own) with a price on at least two marketplaces.</param>
/// <param name="Trades">Items whose lowest price on one marketplace, after the known fee of its seller, is more than the lowest price elsewhere.</param>
/// <param name="Differences">Items that cost more on one marketplace than on another, before fees of a seller.</param>
/// <param name="Cheapest">Per marketplace how many of the compared items cost least there; the most first.</param>
public sealed record PriceGapsReadModel(
    short? GameIdentifier,
    int ComparedCount,
    IReadOnlyList<PriceGapReadModel> Trades,
    IReadOnlyList<PriceGapReadModel> Differences,
    IReadOnlyList<PriceGapMarketplaceReadModel> Cheapest)
{
    public static PriceGapsReadModel None { get; } = new(null, 0, [], [], []);
}
