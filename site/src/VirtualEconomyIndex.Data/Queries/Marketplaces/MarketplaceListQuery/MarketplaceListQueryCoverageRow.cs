#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>Current, priced summaries of one marketplace.</summary>
internal sealed record MarketplaceListQueryCoverageRow(short MarketplaceIdentifier, int VariantCount);
