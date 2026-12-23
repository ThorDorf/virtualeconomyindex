namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>What a reference price rests on.</summary>
/// <param name="MarketplaceCount">How many marketplaces it was made from.</param>
/// <param name="LowestPrice">The lowest of their prices.</param>
/// <param name="HighestPrice">The highest of their prices.</param>
public sealed record TradeUpPriceEvidence(int MarketplaceCount, decimal? LowestPrice, decimal? HighestPrice);
