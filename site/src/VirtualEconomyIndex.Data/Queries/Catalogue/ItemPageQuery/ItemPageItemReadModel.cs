using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The item itself. <see cref="AttributesJson"/> is the game-specific JSON column, returned as its string.</summary>
public sealed record ItemPageItemReadModel(
    int Identifier,
    string Name,
    string Slug,
    string? Description,
    string? ImageSourceUrl,
    string? ImageFileName,
    DateOnly? ReleasedOn,
    ItemStatus Status,
    string ClassKey,
    ItemClassTemplate TemplateName,
    string? RarityName,
    string? RarityColourHex,
    string? AttributesJson);
