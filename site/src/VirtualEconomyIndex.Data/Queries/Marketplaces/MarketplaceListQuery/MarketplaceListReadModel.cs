#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>The displayed marketplaces, ordered by name.</summary>
public sealed record MarketplaceListReadModel(IReadOnlyList<MarketplaceListEntryReadModel> Marketplaces);
