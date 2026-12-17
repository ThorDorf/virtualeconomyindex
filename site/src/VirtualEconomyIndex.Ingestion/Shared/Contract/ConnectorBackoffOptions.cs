namespace VirtualEconomyIndex.Ingestion.Shared;

/// <summary>Pause after HTTP 429 or 403 when no Retry-After header is present (data sources section 1.2, rule 3).</summary>
public sealed class ConnectorBackoffOptions
{
    public int InitialPauseSeconds { get; set; } = 900;

    public int MaximumPauseSeconds { get; set; } = 21600;
}
