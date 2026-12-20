namespace VirtualEconomyIndex.Ingestion.History.Contract;

/// <summary>Statistics of real sales of one item over the last <paramref name="WindowDays"/> days, as the source published them.</summary>
public sealed record SourceWindowStatistic(
    string MarketHashName,
    short WindowDays,
    decimal? Minimum,
    decimal? Maximum,
    decimal? Average,
    decimal? Median,
    int Volume,
    string CurrencyCode);
