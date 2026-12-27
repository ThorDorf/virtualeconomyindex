#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>A marketplace or in-game exchange as one game uses it.</summary>
/// <param name="MarketplaceIdentifier">The marketplace.</param>
/// <param name="Name">The display name.</param>
/// <param name="Slug">The URL slug.</param>
/// <param name="PriceCount">The variants of the game with a price there that has not expired.</param>
/// <param name="CheapestCount">The reference prices of the game whose lowest ask is there.</param>
/// <param name="CheapestShare">The cheapest count divided by all reference prices of the game with a lowest ask, 4 decimals.</param>
/// <param name="LastSeenAtUtc">The newest of these prices.</param>
/// <param name="HasProfile">Whether it has a profile page; an in-game exchange and a price aggregator have none.</param>
public sealed record GameMarketplaceReadModel(
    short MarketplaceIdentifier,
    string Name,
    string Slug,
    int PriceCount,
    int CheapestCount,
    decimal CheapestShare,
    DateTime LastSeenAtUtc,
    bool HasProfile);
