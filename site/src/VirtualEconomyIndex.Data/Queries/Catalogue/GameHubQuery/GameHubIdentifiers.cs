namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The game of a slug, cached on its own so the read model can carry the cache tags of the game.</summary>
internal sealed record GameHubIdentifiers(short Identifier, string Slug, string Name);
