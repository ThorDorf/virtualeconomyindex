#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>What the skins of a game cost in one wear, with the rarity of each.</summary>
public interface IRarityPriceQuery
{
    /// <summary>The items of <paramref name="rarityKeys"/> with a price in the variant <paramref name="wearSlug"/>, the cheapest first. Empty when the game has none.</summary>
    Task<IReadOnlyList<RarityPriceReadModel>> GetAsync(string gameSlug, IReadOnlyList<string> rarityKeys, string wearSlug, CancellationToken cancellationToken);
}
