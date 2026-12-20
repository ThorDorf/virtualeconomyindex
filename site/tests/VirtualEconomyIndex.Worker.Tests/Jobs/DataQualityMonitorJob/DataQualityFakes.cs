using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.DataQualityMonitorJob;

/// <summary>The tests of the checks and of the job set the process-wide gauge values, so they run one after another.</summary>
[CollectionDefinition(Name)]
public sealed class DataQualityMetricsSerialization
{
    public const string Name = "DataQualityMetrics";
}

internal sealed class FakeDataQualityStore : IDataQualityStore
{
    public Dictionary<string, ConnectorHealthRow> Health { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, DateTime> FirstRuns { get; } = new(StringComparer.Ordinal);

    public List<MarketplaceSummaryFreshnessRow> Summaries { get; } = [];

    public ReferenceAskCoverageRow Coverage { get; set; } = new(0, 0);

    public List<JobRunStatusRow> JobRuns { get; } = [];

    public DateTime? FreshSinceUtc { get; private set; }

    public DateTime? OldestSeenAtUtc { get; private set; }

    public int? MinimumCurrentAsks { get; private set; }

    public int? RequestedStatusCount { get; private set; }

    public Task<IReadOnlyDictionary<string, ConnectorHealthRow>> ReadConnectorHealthAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<string, ConnectorHealthRow>>(Health);

    public Task<IReadOnlyDictionary<string, DateTime>> ReadFirstJobRunStartsAsync(
        string jobNamePrefix,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<string, DateTime>>(
            FirstRuns.Where(pair => pair.Key.StartsWith(jobNamePrefix, StringComparison.Ordinal)).ToDictionary(pair => pair.Key, pair => pair.Value));

    public Task<IReadOnlyList<MarketplaceSummaryFreshnessRow>> ReadSummaryFreshnessAsync(DateTime freshSinceUtc, CancellationToken cancellationToken)
    {
        FreshSinceUtc = freshSinceUtc;
        return Task.FromResult<IReadOnlyList<MarketplaceSummaryFreshnessRow>>(Summaries);
    }

    public Task<ReferenceAskCoverageRow> ReadReferenceAskCoverageAsync(
        DateTime oldestSeenAtUtc,
        int minimumCurrentAsks,
        CancellationToken cancellationToken)
    {
        OldestSeenAtUtc = oldestSeenAtUtc;
        MinimumCurrentAsks = minimumCurrentAsks;
        return Task.FromResult(Coverage);
    }

    public Task<IReadOnlyList<JobRunStatusRow>> ReadNewestJobRunStatusesAsync(int count, CancellationToken cancellationToken)
    {
        RequestedStatusCount = count;
        return Task.FromResult<IReadOnlyList<JobRunStatusRow>>(JobRuns);
    }
}

internal sealed class FakeEnabledConnectorSource(params EnabledConnector[] connectors) : IEnabledConnectorSource
{
    public IReadOnlyList<EnabledConnector> GetEnabledConnectors() => connectors;
}

internal static class DataQualityOptionsFactory
{
    public static IOptions<DataQualityMonitorJobOptions> Defaults() => Options.Create(new DataQualityMonitorJobOptions());
}
