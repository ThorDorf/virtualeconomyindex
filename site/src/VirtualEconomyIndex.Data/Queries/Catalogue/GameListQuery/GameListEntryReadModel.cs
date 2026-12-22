namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>A released game with the number of its items, and the code of its own currency when its prices are in that (decision URL-3).</summary>
public sealed record GameListEntryReadModel(
    short GameIdentifier,
    string Slug,
    string Name,
    string ShortName,
    int ItemCount,
    string? NativeCurrencyCode = null);
