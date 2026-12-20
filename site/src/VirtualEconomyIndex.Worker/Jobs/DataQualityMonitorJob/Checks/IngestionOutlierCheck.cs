using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob.Checks;

/// <summary>
/// The first outlier rule of decision PROD-4 (<c>Ingestion:OutlierRejectionFactor</c>) seen from outside:
/// <c>last_rejected_count</c> ÷ <c>last_fetched_count</c> above <c>DataQuality:MaximumRejectedPercent</c>.
/// </summary>
public sealed class IngestionOutlierCheck(
    IDataQualityStore store,
    IEnabledConnectorSource enabledConnectors,
    IOptions<DataQualityMonitorJobOptions> options) : ConnectorShareCheck(store, enabledConnectors)
{
    public const string Name = nameof(IngestionOutlierCheck);

    public override string CheckName => Name;

    protected override string CountedDescription => "rejected as outliers";

    protected override decimal MaximumPercent => options.Value.MaximumRejectedPercent;

    protected override int CountedOf(ConnectorHealthRow row) => row.LastRejectedCount;
}
