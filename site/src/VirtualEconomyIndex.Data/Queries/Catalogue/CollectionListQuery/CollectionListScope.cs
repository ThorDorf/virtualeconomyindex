namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The game behind a slug, cached first so the read model can carry its cache tags.</summary>
internal sealed record CollectionListScope(short GameIdentifier, string GameSlug, string GameName, string GameShortName);
