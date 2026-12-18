#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The game of the variant page.</summary>
public sealed record VariantPageGameReadModel(short Identifier, string Slug, string Name, string ShortName);
