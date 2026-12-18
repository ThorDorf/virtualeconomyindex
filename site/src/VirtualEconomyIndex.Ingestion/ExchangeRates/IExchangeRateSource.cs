namespace VirtualEconomyIndex.Ingestion.ExchangeRates;

/// <summary>Source of the European Central Bank euro reference rates (data sources section 2.11).</summary>
public interface IExchangeRateSource
{
    /// <summary>The rates of the latest published date, plus the euro itself with rate 1.</summary>
    Task<IReadOnlyList<EuroReferenceRate>> GetLatestAsync(CancellationToken cancellationToken);

    /// <summary>The rates of the last 90 days that the bank publishes, plus the euro itself with rate 1 for each date.</summary>
    Task<IReadOnlyList<EuroReferenceRate>> GetLast90DaysAsync(CancellationToken cancellationToken);
}
