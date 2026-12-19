#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>The identifiers of the listed marketplaces, which the cache tags are built from.</summary>
internal sealed record MarketplaceListTagScope(IReadOnlyList<short> MarketplaceIdentifiers);
