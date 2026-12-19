namespace VirtualEconomyIndex.Data.Queries.Content;

/// <summary>The published updates and the upcoming events of one game.</summary>
public sealed record GameUpdateListReadModel(
    GameUpdateListGameReadModel Game,
    IReadOnlyList<GameUpdateListEntryReadModel> Published,
    IReadOnlyList<GameUpdateListEntryReadModel> Upcoming);
