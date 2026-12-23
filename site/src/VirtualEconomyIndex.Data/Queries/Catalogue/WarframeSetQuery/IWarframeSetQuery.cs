#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Reads a set of Warframe with its parts and the price of each (task EXP-035).</summary>
public interface IWarframeSetQuery
{
    /// <summary>The set the item is, or is a part of; null when it is neither, or its parts are not known yet.</summary>
    Task<WarframeSetReadModel?> GetAsync(int itemIdentifier, short gameIdentifier, CancellationToken cancellationToken);
}

/// <summary>A set and what it consists of.</summary>
/// <param name="Set">The set itself.</param>
/// <param name="Parts">Its parts; a part outside the catalogue has no path and no price.</param>
public sealed record WarframeSetReadModel(WarframeSetItemReadModel Set, IReadOnlyList<WarframeSetItemReadModel> Parts);

/// <summary>A set or one of its parts.</summary>
/// <param name="ItemIdentifier">Null for a part outside the catalogue.</param>
/// <param name="Name">The display name; of a part outside the catalogue made from its key.</param>
/// <param name="Slug">The slug of its page, or null when the page is not served.</param>
/// <param name="Quantity">How many the set needs.</param>
/// <param name="Price">The current price of one, in the currency of the game.</param>
public sealed record WarframeSetItemReadModel(int? ItemIdentifier, string Name, string? Slug, int Quantity, decimal? Price);
