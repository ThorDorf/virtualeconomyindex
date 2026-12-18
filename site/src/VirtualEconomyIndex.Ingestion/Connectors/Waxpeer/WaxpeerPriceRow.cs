namespace VirtualEconomyIndex.Ingestion.Connectors.Waxpeer;

/// <summary>
/// One element of the Waxpeer price list, after the parser has read the three fields it uses. The record has no
/// member for <c>steam_price</c> (Waxpeer's copy of Steam data): that field is never read or stored.
/// </summary>
internal sealed record WaxpeerPriceRow(
    string MarketHashName,
    decimal? MinimumPrice,
    int? Count);
