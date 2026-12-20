namespace VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob;

/// <summary>The connectors that are switched on now, read from configuration at every call (the kill switch is live).</summary>
public interface IEnabledConnectorSource
{
    IReadOnlyList<EnabledConnector> GetEnabledConnectors();
}
