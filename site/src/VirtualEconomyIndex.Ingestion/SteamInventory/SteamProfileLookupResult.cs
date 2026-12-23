namespace VirtualEconomyIndex.Ingestion.SteamInventory;

/// <summary>The 17 digit identifier behind a profile name; null unless the status is <see cref="SteamInventoryStatus.Done"/>.</summary>
public sealed record SteamProfileLookupResult(SteamInventoryStatus Status, string? SteamIdentifier);
