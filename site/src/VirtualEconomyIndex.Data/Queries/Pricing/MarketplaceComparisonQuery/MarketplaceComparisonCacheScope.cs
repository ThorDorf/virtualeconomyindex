#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>The item and game of a variant, cached so that the comparison can be cached with its item and price tags.</summary>
internal sealed record MarketplaceComparisonCacheScope(int ItemIdentifier, short GameIdentifier);
