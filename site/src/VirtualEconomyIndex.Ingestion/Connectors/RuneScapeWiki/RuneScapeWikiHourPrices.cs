namespace VirtualEconomyIndex.Ingestion.Connectors.RuneScapeWiki;

/// <summary>What an item cost in one hour, on average: to those who bought at once and to those who sold at once, with the number of each. A price without a trade is null.</summary>
public readonly record struct RuneScapeWikiHourPrices(decimal? BuyPrice, decimal BoughtCount, decimal? SellPrice, decimal SoldCount);
