#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>What every skin of a game costs in each wear, without StatTrak and Souvenir.</summary>
public interface IWearPriceQuery
{
    /// <summary>The items with a price in at least one of the variants <paramref name="wearSlugs"/>, by name. Empty when the game has none.</summary>
    Task<IReadOnlyList<WearPriceReadModel>> GetAsync(string gameSlug, IReadOnlyList<string> wearSlugs, CancellationToken cancellationToken);
}
