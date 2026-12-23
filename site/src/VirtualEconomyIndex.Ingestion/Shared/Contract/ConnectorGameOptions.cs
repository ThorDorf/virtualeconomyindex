namespace VirtualEconomyIndex.Ingestion.Shared;

/// <summary>Bound from <c>Connectors:&lt;ConnectorName&gt;:Games:&lt;game slug&gt;</c>.</summary>
public sealed class ConnectorGameOptions
{
    public bool Enabled { get; set; }

    /// <summary>What the source calls the game in its requests, for example <c>rust</c>.</summary>
    public string SourceGameKey { get; set; } = string.Empty;

    /// <summary>The site of this game, for a source with one site per game; empty for the connector's own <c>BaseAddress</c>.</summary>
    public string BaseAddress { get; set; } = string.Empty;
}
