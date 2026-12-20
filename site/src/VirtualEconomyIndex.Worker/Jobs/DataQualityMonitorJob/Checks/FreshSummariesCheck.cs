using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob.Checks;

/// <summary>
/// Per enabled, displayed marketplace and over all of them, the share of listing summaries with <c>last_seen_at_utc</c> within
/// <c>Freshness:StaleAfterMinutes</c>, against <c>DataQuality:FreshSummariesWarningPercent</c> and
/// <c>FreshSummariesCriticalPercent</c> (a share below the value is a finding). Sets the gauge
/// <see cref="DataQualityMetrics.FreshShareName"/>.
/// </summary>
public sealed class FreshSummariesCheck(
    IDataQualityStore store,
    IOptions<DataQualityMonitorJobOptions> options,
    IOptions<DataQualityFreshnessOptions> freshnessOptions) : IDataQualityCheck
{
    public const string Name = nameof(FreshSummariesCheck);

    public string CheckName => Name;

    public async Task<IReadOnlyList<DataQualityFinding>> RunAsync(DateTime nowUtc, CancellationToken cancellationToken)
    {
        var freshSince = nowUtc - TimeSpan.FromMinutes(freshnessOptions.Value.StaleAfterMinutes);
        var rows = await store.ReadSummaryFreshnessAsync(freshSince, cancellationToken).ConfigureAwait(false);

        var findings = new List<DataQualityFinding>();
        var gauge = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var row in rows.Where(row => row.SummaryCount > 0))
        {
            Evaluate(row.ConnectorName, row.MarketplaceName, row.FreshCount, row.SummaryCount, gauge, findings);
        }

        var total = rows.Sum(row => row.SummaryCount);
        if (total > 0)
        {
            Evaluate(DataQualityMetrics.OverallMarketplace, "All marketplaces", rows.Sum(row => row.FreshCount), total, gauge, findings);
        }

        DataQualityMetrics.SetFreshShares(gauge);
        return findings;
    }

    private void Evaluate(
        string key,
        string subject,
        long freshCount,
        long summaryCount,
        Dictionary<string, double> gauge,
        List<DataQualityFinding> findings)
    {
        var settings = options.Value;
        var percent = 100m * freshCount / summaryCount;
        gauge[key] = (double)percent;

        var severity = percent < settings.FreshSummariesCriticalPercent
            ? LogLevel.Critical
            : percent < settings.FreshSummariesWarningPercent ? LogLevel.Warning : (LogLevel?)null;
        if (severity is { } level)
        {
            findings.Add(new DataQualityFinding(
                Name,
                subject,
                level,
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{subject}: only {percent:0.##} percent of {summaryCount} summaries were seen within {freshnessOptions.Value.StaleAfterMinutes} minutes."),
                percent));
        }
    }
}
