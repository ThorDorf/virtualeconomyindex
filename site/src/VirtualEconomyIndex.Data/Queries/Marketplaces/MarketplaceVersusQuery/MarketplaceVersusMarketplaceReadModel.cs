#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using VirtualEconomyIndex.Data.Fees;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>One side of the comparison.</summary>
/// <param name="Identifier">Marketplace identifier.</param>
/// <param name="Name">Display name.</param>
/// <param name="Slug">Slug.</param>
/// <param name="MarketplaceType">Kind of marketplace.</param>
/// <param name="Fees">The configured fees with their verification date.</param>
public sealed record MarketplaceVersusMarketplaceReadModel(
    short Identifier,
    string Name,
    string Slug,
    MarketplaceType MarketplaceType,
    MarketplaceFeeSettings Fees);
