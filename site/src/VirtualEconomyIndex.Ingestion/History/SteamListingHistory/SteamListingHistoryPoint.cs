namespace VirtualEconomyIndex.Ingestion.History.SteamListingHistory;

/// <summary>One point of the <c>prices</c> array of a listing page, before aggregation to days.</summary>
public sealed record SteamListingHistoryPoint(long UnixSeconds, decimal PriceMedian, int Purchases);
