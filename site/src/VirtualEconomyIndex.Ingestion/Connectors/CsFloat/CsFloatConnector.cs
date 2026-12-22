using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.CsFloat;

/// <summary>
/// CSFloat public price list (data sources section 2.4): one keyless request per poll returns the lowest price and the
/// number of listings of every item for sale. The kill switch is <c>Connectors:CsFloat:Enabled</c>.
/// </summary>
public sealed partial class CsFloatConnector(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<CsFloatOptions> csFloatOptions,
    TimeProvider timeProvider,
    ILogger<CsFloatConnector> logger) : IMarketplaceConnector, INamedConnector
{
    /// <summary>Path of the price list, relative to <c>Connectors:CsFloat:BaseAddress</c>.</summary>
    private const string PriceListPath = "api/v1/listings/price-list";

    public static string StaticConnectorName => "CsFloat";

    public string ConnectorName => StaticConnectorName;

    public ConnectorCapabilities Capabilities { get; } = new(ReturnsCompleteSnapshot: true, RequiresItemList: false);

    public async IAsyncEnumerable<MarketplaceObservation> FetchAsync(
        ConnectorFetchContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!connectorOptions.Get(ConnectorName).Enabled)
        {
            LogPollSkippedWhileSwitchedOff(logger);
            yield break;
        }

        using HttpClient client = httpClientFactory.CreateClient(ConnectorName);
        using HttpResponseMessage response = await client
            .GetAsync(new Uri(PriceListPath, UriKind.Relative), HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        DateTime observedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        await using Stream body = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        CsFloatParseResult result = await CsFloatResponseParser
            .ParseAsync(body, csFloatOptions.CurrentValue.PriceDivisor, observedAtUtc, cancellationToken)
            .ConfigureAwait(false);

        LogPollParsed(logger, result.Observations.Count, result.SkippedRowCount);

        foreach (MarketplaceObservation observation in result.Observations)
        {
            yield return observation;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "CSFloat poll skipped: the connector is switched off")]
    private static partial void LogPollSkippedWhileSwitchedOff(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "CSFloat poll parsed {ObservationCount} observations and skipped {SkippedRowCount} rows")]
    private static partial void LogPollParsed(ILogger logger, int observationCount, int skippedRowCount);
}
