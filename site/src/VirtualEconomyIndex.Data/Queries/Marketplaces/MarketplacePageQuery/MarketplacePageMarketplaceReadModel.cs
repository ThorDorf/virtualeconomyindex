#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

public sealed record MarketplacePageMarketplaceReadModel(
    short Identifier,
    string ConnectorName,
    string Name,
    string Slug,
    string WebsiteUrl,
    MarketplaceType MarketplaceType,
    PermissionStatus PermissionStatus);
