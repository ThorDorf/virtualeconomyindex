namespace VirtualEconomyIndex.Ingestion.Shared;

/// <summary>What one poll of a connector is about.</summary>
/// <param name="GameSlug"><c>games.slug</c> of the polled game.</param>
/// <param name="SourceGameKey">The key of the game at the source.</param>
/// <param name="PollStartedAtUtc">When the poll started.</param>
/// <param name="RequestedMarketHashNames">For a connector with <c>RequiresItemList</c>: the names to ask for, the most valuable first.</param>
/// <param name="ResumeCursor">Where the previous poll of the cycle stopped, or null at the start of a cycle.</param>
/// <param name="RequestedExternalItemIdentifiers">
/// The same for a game whose items have no market hash names: the identifiers of the source (<c>marketplace_variant_mappings</c>), the
/// most valuable first. The list is one whole cycle; a connector that needs several polls for it continues at its resume cursor.
/// </param>
public sealed record ConnectorFetchContext(
    string GameSlug,
    string SourceGameKey,
    DateTime PollStartedAtUtc,
    IReadOnlyList<string> RequestedMarketHashNames,
    string? ResumeCursor,
    IReadOnlyList<string>? RequestedExternalItemIdentifiers = null);
