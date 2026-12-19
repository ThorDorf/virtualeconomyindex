#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>The identifier of a marketplace slug, cached so that the page can be cached under <c>CacheTags.Marketplace(id)</c>.</summary>
internal sealed record MarketplacePageCacheScope(short MarketplaceIdentifier);
