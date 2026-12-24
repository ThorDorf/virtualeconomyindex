#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using VirtualEconomyIndex.Data.Fees;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>One displayed marketplace.</summary>
/// <param name="MarketplaceIdentifier">The marketplace.</param>
/// <param name="ConnectorName">The connector name, the key of the fee configuration.</param>
/// <param name="Name">The display name.</param>
/// <param name="Slug">The URL slug.</param>
/// <param name="WebsiteUrl">The address of the marketplace website.</param>
/// <param name="MarketplaceType">The kind of marketplace.</param>
/// <param name="Fees">The configured fees.</param>
/// <param name="ItemCoverage">Variants of Counter-Strike 2 with a current, priced summary on this marketplace.</param>
/// <param name="CheapestCount">Reference prices of Counter-Strike 2 whose lowest ask is on this marketplace.</param>
/// <param name="CheapestShare">The cheapest count divided by all priced reference prices of the game, 4 decimals.</param>
/// <param name="LastSeenAtUtc">The newest summary of this marketplace, or <c>null</c> when it has none.</param>
public sealed record MarketplaceListEntryReadModel(
    short MarketplaceIdentifier,
    string ConnectorName,
    string Name,
    string Slug,
    string WebsiteUrl,
    MarketplaceType MarketplaceType,
    MarketplaceFeeSettings Fees,
    int ItemCoverage,
    int CheapestCount,
    decimal CheapestShare,
    DateTime? LastSeenAtUtc);
