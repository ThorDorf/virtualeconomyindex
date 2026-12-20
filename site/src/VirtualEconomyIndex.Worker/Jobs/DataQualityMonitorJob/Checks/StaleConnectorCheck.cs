using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob.Checks;

/// <summary>
/// Per enabled connector, the time since <c>connector_health.last_success_at_utc</c> (or since the connector's first
/// <c>job_runs</c> row when it has never succeeded) in units of its <c>PollingIntervalSeconds</c>, against
/// <c>DataQuality:ConnectorWarningIntervals</c> and <c>ConnectorCriticalIntervals</c> (architecture section 9.7). A connector with
/// neither a success nor a run has nothing to measure. Sets the gauge <see cref="DataQualityMetrics.ConnectorIntervalsName"/>.
/// </summary>
public sealed class StaleConnectorCheck(
    IDataQualityStore store,
    IEnabledConnectorSource enabledConnectors,
    IOptions<DataQualityMonitorJobOptions> options) : IDataQualityCheck
{
    public const string Name = nameof(StaleConnectorCheck);

    public string CheckName => Name;

    public async Task<IReadOnlyList<DataQualityFinding>> RunAsync(DateTime nowUtc, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var connectors = enabledConnectors.GetEnabledConnectors();
        var health = await store.ReadConnectorHealthAsync(cancellationToken).ConfigureAwait(false);
        var firstRuns = await store
            .ReadFirstJobRunStartsAsync(JobScheduleReader.ConnectorPollingJobNamePrefix, cancellationToken)
            .ConfigureAwait(false);

        var findings = new List<DataQualityFinding>();
        var gauge = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var connector in connectors)
        {
            DateTime? since = health.TryGetValue(connector.ConnectorName, out var row) ? row.LastSuccessAtUtc : null;
            if (since is null
                && firstRuns.TryGetValue(JobScheduleReader.ConnectorPollingJobNamePrefix + connector.ConnectorName, out var firstRun))
            {
                since = firstRun;
            }

            if (since is not { } start || connector.PollingIntervalSeconds <= 0)
            {
                continue;
            }

            var intervals = (decimal)(nowUtc - start).TotalSeconds / connector.PollingIntervalSeconds;
            gauge[connector.ConnectorName] = (double)intervals;

            var severity = intervals >= settings.ConnectorCriticalIntervals
                ? LogLevel.Critical
                : intervals >= settings.ConnectorWarningIntervals ? LogLevel.Warning : (LogLevel?)null;
            if (severity is { } level)
            {
                findings.Add(new DataQualityFinding(
                    Name,
                    connector.ConnectorName,
                    level,
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"Connector {connector.ConnectorName} has had no successful poll for {intervals:0.##} polling intervals."),
                    intervals));
            }
        }

        DataQualityMetrics.SetConnectorIntervals(gauge);
        return findings;
    }
}
