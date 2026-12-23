namespace VirtualEconomyIndex.Ingestion.Connectors.RuneScapeWiki;

/// <summary>The trades of the five minutes from <paramref name="StartUtc"/> on, for the items that were traded.</summary>
public sealed record RuneScapeWikiRecentTrades(DateTime StartUtc, IReadOnlyList<RuneScapeWikiRecentTrade> Trades);

/// <summary>The average price of an item in those minutes and how many were traded.</summary>
public sealed record RuneScapeWikiRecentTrade(int ItemIdentifier, decimal AveragePrice, decimal Volume);
