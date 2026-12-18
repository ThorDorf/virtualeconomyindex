namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The identifiers behind a game and item slug, cached first so the read model can carry its cache tags.</summary>
internal sealed record ItemPageIdentifiers(int ItemIdentifier, short GameIdentifier);
