namespace VirtualEconomyIndex.Ingestion.SteamInventory;

/// <summary>One read of an inventory; <paramref name="Lines"/> is empty unless the status is <see cref="SteamInventoryStatus.Done"/>.</summary>
public sealed record SteamInventoryFetchResult(SteamInventoryStatus Status, IReadOnlyList<SteamInventoryLine> Lines)
{
    /// <summary>The pieces of <see cref="Lines"/> whose version is known; they are in the lines too.</summary>
    public IReadOnlyList<SteamInventoryVersionLine> Versions { get; init; } = [];
}
