namespace VirtualEconomyIndex.Ingestion.Connectors.RuneScapeWiki;

/// <summary>The trades of one finished day (Coordinated Universal Time), for the items that were traded.</summary>
public sealed record RuneScapeWikiDailyTrades(DateOnly Day, IReadOnlyList<RuneScapeWikiDailyTrade> Trades);

/// <summary>The average price of an item on that day and how many were traded.</summary>
public sealed record RuneScapeWikiDailyTrade(int ItemIdentifier, decimal AveragePrice, int Volume);
