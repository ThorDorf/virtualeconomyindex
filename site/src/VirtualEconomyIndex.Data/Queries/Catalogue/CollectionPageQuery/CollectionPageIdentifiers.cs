namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The identifiers behind a game and collection slug, cached first so the read model can carry its cache tags.</summary>
internal sealed record CollectionPageIdentifiers(int CollectionIdentifier, short GameIdentifier);
