namespace VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob;

/// <summary>The read-only queries of the data-quality checks (task ING-048). Nothing here writes.</summary>
public interface IDataQualityStore
{
    Task<IReadOnlyDictionary<string, ConnectorHealthRow>> ReadConnectorHealthAsync(CancellationToken cancellationToken);

    /// <summary>The start of the first <c>job_runs</c> row of each job whose name starts with <paramref name="jobNamePrefix"/>, by job name.</summary>
    Task<IReadOnlyDictionary<string, DateTime>> ReadFirstJobRunStartsAsync(
        string jobNamePrefix,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<MarketplaceSummaryFreshnessRow>> ReadSummaryFreshnessAsync(DateTime freshSinceUtc, CancellationToken cancellationToken);

    /// <summary>
    /// Variants with at least <paramref name="minimumCurrentAsks"/> current asks (the eligibility of <c>ReferencePriceJob</c>,
    /// seen since <paramref name="oldestSeenAtUtc"/>), and those whose <c>reference_prices.marketplace_count</c> is lower than their ask count.
    /// </summary>
    Task<ReferenceAskCoverageRow> ReadReferenceAskCoverageAsync(
        DateTime oldestSeenAtUtc,
        int minimumCurrentAsks,
        CancellationToken cancellationToken);

    /// <summary>The newest <paramref name="count"/> finished rows of every job (a row still <c>Running</c> is left out).</summary>
    Task<IReadOnlyList<JobRunStatusRow>> ReadNewestJobRunStatusesAsync(int count, CancellationToken cancellationToken);
}
