#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The item of the variant page, with its image fields.</summary>
public sealed record VariantPageItemReadModel(
    int Identifier,
    string Name,
    string Slug,
    string? ImageSourceUrl,
    string? ImageFileName);
