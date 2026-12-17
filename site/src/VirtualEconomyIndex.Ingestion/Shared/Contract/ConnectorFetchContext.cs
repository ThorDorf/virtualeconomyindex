namespace VirtualEconomyIndex.Ingestion.Shared;

public sealed record ConnectorFetchContext(
    string GameSlug,
    string SourceGameKey,
    DateTime PollStartedAtUtc,
    IReadOnlyList<string> RequestedMarketHashNames,
    string? ResumeCursor);
