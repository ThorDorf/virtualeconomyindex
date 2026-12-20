using System.Diagnostics.Metrics;
using VirtualEconomyIndex.Data.Composition.Hosting;

namespace VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob;

/// <summary>
/// The two gauges of task ING-048 on <see cref="Telemetry.Meter"/>. The checks replace the values at every run; a gauge reads
/// the values of the latest run.
/// </summary>
public static class DataQualityMetrics
{
    public const string ConnectorIntervalsName = "virtualeconomyindex.connector.intervals_since_success";

    public const string FreshShareName = "virtualeconomyindex.summaries.fresh_share";

    public const string ConnectorNameTag = "connector_name";

    public const string MarketplaceTag = "marketplace";

    /// <summary>The <see cref="MarketplaceTag"/> value of the share over every displayed marketplace.</summary>
    public const string OverallMarketplace = "all";

    private static IReadOnlyDictionary<string, double> connectorIntervals = new Dictionary<string, double>();
    private static IReadOnlyDictionary<string, double> freshShares = new Dictionary<string, double>();

    static DataQualityMetrics()
    {
        Telemetry.Meter.CreateObservableGauge(
            ConnectorIntervalsName,
            () => Volatile.Read(ref connectorIntervals)
                .Select(pair => new Measurement<double>(pair.Value, new KeyValuePair<string, object?>(ConnectorNameTag, pair.Key))),
            "{interval}",
            "Polling intervals since the last successful poll of an enabled connector.");
        Telemetry.Meter.CreateObservableGauge(
            FreshShareName,
            () => Volatile.Read(ref freshShares)
                .Select(pair => new Measurement<double>(pair.Value, new KeyValuePair<string, object?>(MarketplaceTag, pair.Key))),
            "%",
            "Share of marketplace listing summaries seen within Freshness:StaleAfterMinutes.");
    }

    /// <summary>Replaces the gauge values, keyed by connector name.</summary>
    public static void SetConnectorIntervals(IReadOnlyDictionary<string, double> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        Volatile.Write(ref connectorIntervals, values);
    }

    /// <summary>Replaces the gauge values, keyed by marketplace connector name, plus <see cref="OverallMarketplace"/>.</summary>
    public static void SetFreshShares(IReadOnlyDictionary<string, double> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        Volatile.Write(ref freshShares, values);
    }
}
