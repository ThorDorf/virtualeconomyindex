namespace VirtualEconomyIndex.Ingestion.SteamInventory;

public enum SteamInventoryStatus
{
    Done,
    PrivateInventory,
    NotFound,

    /// <summary>Steam refused, failed or did not answer in time, or an earlier refusal still pauses the reads.</summary>
    SourceUnavailable,
}
