#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>A price list of a game, ordered by the value traded per day.</summary>
/// <param name="GameIdentifier">The game, for the cache tags of the page.</param>
/// <param name="GameName">The display name of the game.</param>
/// <param name="LastDate">The last complete day of the list.</param>
/// <param name="Rows">The items; empty while the game has no prices.</param>
public sealed record ItemPriceListReadModel(
    short GameIdentifier,
    string GameName,
    DateOnly LastDate,
    IReadOnlyList<ItemPriceListRowReadModel> Rows);
