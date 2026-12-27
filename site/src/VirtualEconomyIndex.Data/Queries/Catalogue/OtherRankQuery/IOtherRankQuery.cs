#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// The price of the rank a list does not show: a mod or an arcane of Warframe trades unranked and at its highest rank, and its
/// page opens with one of the two.
/// </summary>
public interface IOtherRankQuery
{
    /// <summary>By the slug of the item. Items of the category without a second rank, or without a price for it, are left out.</summary>
    Task<IReadOnlyDictionary<string, OtherRankReadModel>> GetAsync(short gameIdentifier, string categoryPath, CancellationToken cancellationToken);
}

/// <summary>The other rank of an item with its price in the currency of the game.</summary>
/// <param name="ItemSlug">The slug of the item.</param>
/// <param name="Label">How players call the rank, such as "Unranked".</param>
/// <param name="Price">The current price.</param>
public sealed record OtherRankReadModel(string ItemSlug, string Label, decimal Price);
