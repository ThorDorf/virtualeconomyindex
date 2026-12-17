namespace VirtualEconomyIndex.Ingestion.Connectors.WhiteMarket;

/// <summary>
/// One element of the White.market price export, after the parser has read the four fields it uses. Every other
/// field of the element is discarded by the parser.
/// </summary>
internal sealed record WhiteMarketPriceRow(
    string MarketHashName,
    decimal? Price,
    int? ProductCount,
    string? ProductLink);
