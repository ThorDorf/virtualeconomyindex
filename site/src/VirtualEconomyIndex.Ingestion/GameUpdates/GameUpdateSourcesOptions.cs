namespace VirtualEconomyIndex.Ingestion.GameUpdates;

/// <summary>Bound from <c>GameUpdates</c>; only <c>Sources</c> is read here (architecture section 8).</summary>
public sealed class GameUpdateSourcesOptions
{
    public const string SectionName = "GameUpdates";

    /// <summary>The news source of each game, keyed by game slug (for example <c>cs2</c>).</summary>
    public Dictionary<string, GameUpdateSourceOptions> Sources { get; set; } = new(StringComparer.Ordinal);
}

/// <summary>The news source of one game.</summary>
public sealed class GameUpdateSourceOptions
{
    /// <summary>Path and query relative to the connector's <c>BaseAddress</c>.</summary>
    public string NewsFeedUrl { get; set; } = string.Empty;

    /// <summary>The feed names whose posts count as official. A post of any other feed is ignored.</summary>
    public List<string> OfficialFeedNames { get; set; } = [];
}
