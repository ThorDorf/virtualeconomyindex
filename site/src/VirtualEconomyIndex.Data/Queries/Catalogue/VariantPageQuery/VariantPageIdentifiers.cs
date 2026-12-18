#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The identifiers behind the three slugs, cached first so the read model can carry its cache tags.</summary>
internal sealed record VariantPageIdentifiers(int VariantIdentifier, int ItemIdentifier, short GameIdentifier);
