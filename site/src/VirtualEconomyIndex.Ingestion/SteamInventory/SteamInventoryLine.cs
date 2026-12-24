namespace VirtualEconomyIndex.Ingestion.SteamInventory;

/// <summary>One kind of item in an inventory.</summary>
/// <param name="MarketHashName">The market name, by which a variant is found.</param>
/// <param name="Quantity">How many of it.</param>
public sealed record SteamInventoryLine(string MarketHashName, int Quantity);
