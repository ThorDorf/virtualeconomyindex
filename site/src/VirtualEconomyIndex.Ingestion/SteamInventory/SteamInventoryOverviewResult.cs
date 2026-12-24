namespace VirtualEconomyIndex.Ingestion.SteamInventory;

/// <summary>The games of a public inventory; the identifier and the games are set only when the status is <see cref="SteamInventoryStatus.Done"/>.</summary>
/// <param name="Status">How the read ended.</param>
/// <param name="SteamIdentifier">The 17 digits.</param>
/// <param name="GameSlugs">The configured games the player has items of, the one with the most items first.</param>
public sealed record SteamInventoryOverviewResult(SteamInventoryStatus Status, string? SteamIdentifier, IReadOnlyList<string> GameSlugs);
