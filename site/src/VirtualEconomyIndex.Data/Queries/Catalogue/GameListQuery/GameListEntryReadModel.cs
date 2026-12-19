namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>A released game with the number of its items.</summary>
public sealed record GameListEntryReadModel(
    short GameIdentifier,
    string Slug,
    string Name,
    string ShortName,
    int ItemCount);
