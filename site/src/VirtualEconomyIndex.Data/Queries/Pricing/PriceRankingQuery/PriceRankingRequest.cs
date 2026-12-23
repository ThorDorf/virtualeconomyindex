#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <param name="GameSlug">The slug of the game, such as <c>cs2</c>.</param>
/// <param name="CategoryPath">The category, with everything below it; null for the whole game.</param>
/// <param name="Direction">Which end of the prices.</param>
/// <param name="MinimumMarketplaceCount">The lowest number of marketplaces with the variant for sale, so that one odd listing cannot rank.</param>
/// <param name="ItemCount">The number of items.</param>
/// <param name="NamePart">Only items whose name has this in it, such as <c>Charizard</c>; null for every item.</param>
public sealed record PriceRankingRequest(
    string GameSlug,
    string? CategoryPath,
    PriceRankingDirection Direction,
    int MinimumMarketplaceCount,
    int ItemCount,
    string? NamePart = null);
