namespace VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;

/// <summary>The values of <see cref="NotificationTemplateNames.ItemsMoved"/>. Prices are already written in the currency of the game.</summary>
/// <param name="Items">The largest moves on the list, the largest first; at least one.</param>
/// <param name="OtherCount">How many more items moved.</param>
/// <param name="PricesAtUtc">When the oldest of the prices was calculated.</param>
/// <param name="SmallestMoveText">The move an item needs, such as "10%".</param>
/// <param name="ListPath">The page of the list.</param>
/// <param name="StopPath">The page that ends these emails without a sign-in.</param>
public sealed record ItemsMovedPayload(
    IReadOnlyList<ItemsMovedItem> Items,
    int OtherCount,
    DateTime PricesAtUtc,
    string SmallestMoveText,
    string ListPath,
    string StopPath);
