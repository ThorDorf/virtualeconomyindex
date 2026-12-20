using System.Globalization;
using Microsoft.Extensions.Logging;

namespace VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob.Checks;

/// <summary>
/// The shared shape of <see cref="IngestionOutlierCheck"/> and <see cref="UnmatchedNamesCheck"/>: per enabled connector, a count of
/// the last poll divided by <c>last_fetched_count</c>, above a maximum percentage, is a warning. A poll that fetched nothing has no share.
/// </summary>
public abstract class ConnectorShareCheck(IDataQualityStore store, IEnabledConnectorSource enabledConnectors) : IDataQualityCheck
{
    public abstract string CheckName { get; }

    /// <summary>What the counted observations are called in the message, for example "rejected".</summary>
    protected abstract string CountedDescription { get; }

    protected abstract decimal MaximumPercent { get; }

    protected abstract int CountedOf(ConnectorHealthRow row);

    public async Task<IReadOnlyList<DataQualityFinding>> RunAsync(DateTime nowUtc, CancellationToken cancellationToken)
    {
        var connectors = enabledConnectors.GetEnabledConnectors();
        if (connectors.Count == 0)
        {
            return [];
        }

        var health = await store.ReadConnectorHealthAsync(cancellationToken).ConfigureAwait(false);
        var findings = new List<DataQualityFinding>();
        foreach (var connector in connectors)
        {
            if (!health.TryGetValue(connector.ConnectorName, out var row) || row.LastFetchedCount <= 0)
            {
                continue;
            }

            var percent = 100m * CountedOf(row) / row.LastFetchedCount;
            if (percent > MaximumPercent)
            {
                findings.Add(new DataQualityFinding(
                    CheckName,
                    connector.ConnectorName,
                    LogLevel.Warning,
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"The last poll of {connector.ConnectorName} {CountedDescription} {percent:0.##} percent of {row.LastFetchedCount} fetched observations (limit {MaximumPercent:0.##})."),
                    percent));
            }
        }

        return findings;
    }
}
