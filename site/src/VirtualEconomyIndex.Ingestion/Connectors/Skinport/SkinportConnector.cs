using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.Skinport;

/// <summary>
/// Skinport's bulk item list: one request per poll returns the lowest ask of every item (data sources section 2.3).
/// The request path and query are fixed by the documentation; the source game key is sent as <c>app_id</c>.
/// </summary>
public sealed partial class SkinportConnector(
    IHttpClientFactory httpClientFactory,
    TimeProvider timeProvider,
    SkinportVersionPrices versionPrices,
    ILogger<SkinportConnector> logger) : IMarketplaceConnector, INamedConnector
{
    /// <summary>Documented request parameter: prices are requested in United States dollars (URL-3), so no conversion is needed.</summary>
    private const string RequestedCurrencyCode = "USD";

    /// <summary>Documented request parameter: <c>tradable=false</c> is the documented default, so the list is not filtered.</summary>
    private const string TradableFilter = "false";

    public static string StaticConnectorName => "Skinport";

    public string ConnectorName => StaticConnectorName;

    public ConnectorCapabilities Capabilities { get; } = new(ReturnsCompleteSnapshot: true, RequiresItemList: false);

    public async IAsyncEnumerable<MarketplaceObservation> FetchAsync(
        ConnectorFetchContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        string relativeAddress = $"v1/items?app_id={Uri.EscapeDataString(context.SourceGameKey)}"
            + $"&currency={RequestedCurrencyCode}&tradable={TradableFilter}";

        using HttpClient client = httpClientFactory.CreateClient(ConnectorName);
        using HttpRequestMessage request = new(HttpMethod.Get, new Uri(relativeAddress, UriKind.Relative));

        // Without "br" Skinport answers HTTP 406 (data sources section 2.3). The shared handler decompresses Brotli.
        request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue("br"));

        using HttpResponseMessage response = await client
            .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        // The observation time is the time the response was received (procedure C6).
        DateTime observedAtUtc = timeProvider.GetUtcNow().UtcDateTime;

        await using Stream responseStream = await response.Content
            .ReadAsStreamAsync(cancellationToken)
            .ConfigureAwait(false);
        SkinportParseResult result = await SkinportResponseParser
            .ParseAsync(responseStream, observedAtUtc, cancellationToken)
            .ConfigureAwait(false);

        versionPrices.Set(context.SourceGameKey, result.VersionPrices);
        LogParsed(result.Observations.Count, result.SkippedRowCount);

        foreach (MarketplaceObservation observation in result.Observations)
        {
            yield return observation;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Skinport response parsed: {ObservationCount} observations, {SkippedRowCount} rows skipped.")]
    private partial void LogParsed(int observationCount, int skippedRowCount);
}
