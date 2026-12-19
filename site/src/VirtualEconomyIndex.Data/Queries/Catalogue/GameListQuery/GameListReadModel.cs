namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The released games, ordered by sort order and then by name.</summary>
public sealed record GameListReadModel(IReadOnlyList<GameListEntryReadModel> Games);
