namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>What an item costs now, <see cref="LowestPrice"/>, and what the best buy order pays for it, in the currency of the game.</summary>
public sealed record BuyOrderPriceReadModel(string Name, string PagePath, decimal LowestPrice, decimal HighestBuyOrderPrice);
