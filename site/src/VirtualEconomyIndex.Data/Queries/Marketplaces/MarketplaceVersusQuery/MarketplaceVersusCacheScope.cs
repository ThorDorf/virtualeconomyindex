#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>The two marketplaces of a slug pair, cached so that the page can be cached under both marketplace tags.</summary>
internal sealed record MarketplaceVersusCacheScope(MarketplaceVersusMarketplaceReadModel First, MarketplaceVersusMarketplaceReadModel Second);
