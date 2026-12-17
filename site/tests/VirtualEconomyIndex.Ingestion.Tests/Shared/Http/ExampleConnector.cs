using System.Runtime.CompilerServices;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Tests.Shared.Http;

/// <summary>A connector that sends one request per fetch and returns no observations.</summary>
internal sealed class ExampleConnector(IHttpClientFactory httpClientFactory) : IMarketplaceConnector, INamedConnector
{
    public static string StaticConnectorName => "Example";

    public string ConnectorName => StaticConnectorName;

    public ConnectorCapabilities Capabilities { get; } = new(ReturnsCompleteSnapshot: true, RequiresItemList: false);

    public async IAsyncEnumerable<MarketplaceObservation> FetchAsync(
        ConnectorFetchContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using HttpClient client = httpClientFactory.CreateClient(ConnectorName);
        using HttpResponseMessage response = await client.GetAsync(new Uri("prices", UriKind.Relative), cancellationToken);
        response.EnsureSuccessStatusCode();
        yield break;
    }
}
