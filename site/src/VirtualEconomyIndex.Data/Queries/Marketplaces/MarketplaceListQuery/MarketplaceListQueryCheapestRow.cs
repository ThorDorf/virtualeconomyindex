#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>Priced reference prices grouped by the marketplace holding the lowest ask (<c>null</c>: none recorded).</summary>
internal sealed record MarketplaceListQueryCheapestRow(short? LowestMarketplaceIdentifier, int RowCount);
