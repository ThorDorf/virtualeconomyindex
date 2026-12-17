namespace VirtualEconomyIndex.Ingestion.Shared;

/// <summary>
/// Implemented by every connector. <see cref="StaticConnectorName"/> returns the same value as
/// <see cref="IMarketplaceConnector.ConnectorName"/>.
/// </summary>
public interface INamedConnector
{
    static abstract string StaticConnectorName { get; }
}
