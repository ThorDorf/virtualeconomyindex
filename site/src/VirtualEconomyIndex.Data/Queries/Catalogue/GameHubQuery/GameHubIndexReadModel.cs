namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>A live index of the game. <paramref name="ChangePercent"/> is against the previous close, null when there is none.</summary>
public sealed record GameHubIndexReadModel(
    string Slug,
    string Name,
    decimal? Value,
    decimal? PreviousCloseValue,
    decimal? ChangePercent);
