namespace VirtualEconomyIndex.Ingestion.ExchangeRates;

/// <summary>Source of the European Central Bank euro reference rates (data sources section 2.11).</summary>
public interface IExchangeRateSource
{
    /// <summary>The rates of the latest published date, plus the euro itself with rate 1.</summary>
    Task<IReadOnlyList<EuroReferenceRate>> GetLatestAsync(CancellationToken cancellationToken);

    /// <summary>The rates of the last 90 days that the bank publishes, plus the euro itself with rate 1 for each date.</summary>
    Task<IReadOnlyList<EuroReferenceRate>> GetLast90DaysAsync(CancellationToken cancellationToken);

    /// <summary>Every rate since 1999 that the bank publishes (<c>eurofxref-hist.xml</c>), plus the euro itself with rate 1 for each date.</summary>
    /// <remarks>
    /// Has a default body so that a source written before the history file was added (for example the fake of the
    /// ExchangeRateImportJob tests) still compiles; <see cref="EuropeanCentralBankClient"/> overrides it.
    /// </remarks>
    Task<IReadOnlyList<EuroReferenceRate>> GetFullHistoryAsync(CancellationToken cancellationToken) =>
        throw new NotSupportedException("This exchange-rate source does not provide the full history.");
}
