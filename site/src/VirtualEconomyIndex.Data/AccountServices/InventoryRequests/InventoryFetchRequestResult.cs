namespace VirtualEconomyIndex.Data.AccountServices.InventoryRequests;

/// <summary>The answer to a request; <paramref name="ResultToken"/> is set when it was accepted.</summary>
public sealed record InventoryFetchRequestResult(InventoryFetchRequestStatus Status, string? ResultToken);
