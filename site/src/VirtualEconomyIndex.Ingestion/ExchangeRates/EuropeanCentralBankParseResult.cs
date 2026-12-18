namespace VirtualEconomyIndex.Ingestion.ExchangeRates;

/// <summary>The rates of one file and the number of rows that were skipped as malformed.</summary>
public sealed record EuropeanCentralBankParseResult(IReadOnlyList<EuroReferenceRate> Rates, int SkippedRowCount);
