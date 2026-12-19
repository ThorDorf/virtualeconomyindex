namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The identifiers behind a game and container slug, cached first so the read model can carry its cache tags.</summary>
internal sealed record ContainerPageIdentifiers(int ContainerIdentifier, int ContainerItemIdentifier, short GameIdentifier);
