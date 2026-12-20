using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob.Checks;

/// <summary><c>last_unmatched_count</c> ÷ <c>last_fetched_count</c> above <c>DataQuality:MaximumUnmatchedPercent</c>.</summary>
public sealed class UnmatchedNamesCheck(
    IDataQualityStore store,
    IEnabledConnectorSource enabledConnectors,
    IOptions<DataQualityMonitorJobOptions> options) : ConnectorShareCheck(store, enabledConnectors)
{
    public const string Name = nameof(UnmatchedNamesCheck);

    public override string CheckName => Name;

    protected override string CountedDescription => "left unmatched";

    protected override decimal MaximumPercent => options.Value.MaximumUnmatchedPercent;

    protected override int CountedOf(ConnectorHealthRow row) => row.LastUnmatchedCount;
}
