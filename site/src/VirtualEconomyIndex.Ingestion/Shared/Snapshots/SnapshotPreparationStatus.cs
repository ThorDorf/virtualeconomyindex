namespace VirtualEconomyIndex.Ingestion.Shared;

/// <summary>The state of a snapshot prepared in steps (decision DATA-9).</summary>
public enum SnapshotPreparationStatus
{
    /// <summary>The preparation continues at the next step from the returned cursor; nothing is applied.</summary>
    InProgress,

    /// <summary>The staged snapshot is complete; <see cref="IMarketplaceConnector.FetchAsync"/> emits it.</summary>
    Ready,
}
