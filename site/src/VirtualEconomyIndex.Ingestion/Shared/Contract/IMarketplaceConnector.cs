namespace VirtualEconomyIndex.Ingestion.Shared;

public interface IMarketplaceConnector
{
    /// <summary>Equals <c>Connectors:&lt;ConnectorName&gt;</c> and <c>marketplaces.connector_name</c>.</summary>
    string ConnectorName { get; }

    ConnectorCapabilities Capabilities { get; }

    IAsyncEnumerable<MarketplaceObservation> FetchAsync(ConnectorFetchContext context, CancellationToken cancellationToken);
}
