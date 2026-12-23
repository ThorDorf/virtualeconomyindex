#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>A released game with the displayed places its items are traded on, the one with the most prices first.</summary>
public sealed record GameMarketplacesReadModel(string GameSlug, string GameName, IReadOnlyList<GameMarketplaceReadModel> Marketplaces);
