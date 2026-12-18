namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>A pinned listing summary; a null quantity, buy order or sales count is generated like any other.</summary>
internal sealed record PinnedAsk(decimal Price, int? Quantity, decimal? HighestBuyOrderPrice, int? SalesCountLast24Hours);
