namespace VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob;

/// <summary>A marketplace connector whose <c>Connectors:&lt;ConnectorName&gt;:Enabled</c> is true, with its polling interval.</summary>
public sealed record EnabledConnector(string ConnectorName, int PollingIntervalSeconds);
