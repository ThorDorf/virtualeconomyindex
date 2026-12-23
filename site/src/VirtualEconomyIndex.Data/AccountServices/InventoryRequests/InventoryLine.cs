namespace VirtualEconomyIndex.Data.AccountServices.InventoryRequests;

/// <summary>One kind of item in a stored inventory.</summary>
public sealed record InventoryLine(string MarketHashName, int Quantity);
