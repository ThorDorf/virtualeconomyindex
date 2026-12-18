namespace VirtualEconomyIndex.Ingestion.GameUpdates;

/// <summary>The official posts of one response and the number of malformed items that were skipped.</summary>
public sealed record SteamNewsFeedParseResult(IReadOnlyList<GameNewsPost> Posts, int SkippedCount);
