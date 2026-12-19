#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>One point of the cheapest-share history. No table stores this history yet, so the list is always empty.</summary>
public sealed record MarketplacePageCheapestSharePointReadModel(DateOnly Date, decimal Share);
