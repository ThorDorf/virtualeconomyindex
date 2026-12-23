namespace VirtualEconomyIndex.Ingestion.Shared;

/// <summary>Pause after HTTP 429 or 403 when no Retry-After header is present (data sources section 1.2, rule 3).</summary>
public sealed class ConnectorBackoffOptions
{
    public int InitialPauseSeconds { get; set; } = 900;

    public int MaximumPauseSeconds { get; set; } = 21600;

    /// <summary>False for a source whose HTTP 403 is an answer about one record, such as a private profile, and no refusal of our requests.</summary>
    public bool PauseOnForbidden { get; set; } = true;
}
