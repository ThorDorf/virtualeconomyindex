namespace VirtualEconomyIndex.Ingestion.SteamInventory;

/// <summary>One kind of item in an inventory.</summary>
/// <param name="MarketHashName">The market name, by which a variant is found.</param>
/// <param name="Quantity">How many of it.</param>
public sealed record SteamInventoryLine(string MarketHashName, int Quantity);

/// <summary>Pieces of a line that are a version with a price of its own, such as the ruby of a knife whose market name does not say so.</summary>
/// <param name="MarketHashName">The market name, shared by all versions.</param>
/// <param name="Version">The version, such as "Ruby" or "Phase 2".</param>
/// <param name="Icon">The key of the picture of this version at Steam.</param>
/// <param name="Quantity">How many of the pieces of the line are this version.</param>
public sealed record SteamInventoryVersionLine(string MarketHashName, string Version, string Icon, int Quantity);
