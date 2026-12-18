namespace VirtualEconomyIndex.Ingestion.ExchangeRates;

/// <summary>
/// One European Central Bank euro reference rate: <paramref name="UnitsPerEuro"/> units of <paramref name="CurrencyCode"/>
/// for one euro on <paramref name="RateDate"/>. Rates are per euro, not per dollar; conversion happens in the job (ING-022).
/// </summary>
public sealed record EuroReferenceRate(DateOnly RateDate, string CurrencyCode, decimal UnitsPerEuro);
