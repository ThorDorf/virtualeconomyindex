#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The variant itself. <see cref="AttributesJson"/> is the game-specific JSON column, returned as its string.</summary>
public sealed record VariantPageVariantReadModel(
    int Identifier,
    string Slug,
    string Label,
    string? AttributesJson,
    string? MarketHashName);
