namespace VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;

/// <summary>
/// Calculates the indicative value of every <c>Live</c> index and stores it as the hourly value of the hour of
/// <c>asOfUtc</c> (architecture section 4.2, row <c>IndexCalculationJob</c>; PROD-3). <c>IndexCalculationJob</c> calls it every hour
/// and <c>GameUpdateMonitorJob</c> more often during event mode; a second call in the same hour overwrites that hour's row.
/// Registered as a scoped service.
/// </summary>
public interface IIndexCalculationRunner
{
    /// <summary>Calculates and stores the values; throws on a database or calculation error.</summary>
    Task<IndexCalculationSummary> CalculateAsync(DateTime asOfUtc, CancellationToken cancellationToken);
}
