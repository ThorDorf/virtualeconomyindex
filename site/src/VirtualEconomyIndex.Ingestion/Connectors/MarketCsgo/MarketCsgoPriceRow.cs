namespace VirtualEconomyIndex.Ingestion.Connectors.MarketCsgo;

/// <summary>
/// One element of the Market.CSGO price file after the parser has read the three fields it uses. Every other field
/// of the element is discarded by the parser.
/// </summary>
internal sealed record MarketCsgoPriceRow(string MarketHashName, decimal? Price, int? Volume);
