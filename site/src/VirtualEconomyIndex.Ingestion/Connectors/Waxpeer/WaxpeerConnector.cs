using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.Waxpeer;

/// <summary>
/// Waxpeer public price list (data sources section 2.6): one keyless request per poll, one observation per market
/// hash name. The kill switch is <c>Connectors:Waxpeer:Enabled</c>. The same list serves several games: a game of
/// <c>Connectors:Waxpeer:Games</c> is asked for by its <c>SourceGameKey</c>, every other by <c>GameParameter</c>.
/// </summary>
public sealed partial class WaxpeerConnector(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<WaxpeerOptions> waxpeerOptions,
    TimeProvider timeProvider,
    ILogger<WaxpeerConnector> logger) : IMarketplaceConnector, INamedConnector
{
    public static string StaticConnectorName => "Waxpeer";

    public string ConnectorName => StaticConnectorName;

    public ConnectorCapabilities Capabilities { get; } = new(ReturnsCompleteSnapshot: true, RequiresItemList: false);

    public async IAsyncEnumerable<MarketplaceObservation> FetchAsync(
        ConnectorFetchContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        ConnectorOptions shared = connectorOptions.Get(ConnectorName);
        if (!shared.Enabled)
        {
            LogPollSkippedWhileSwitchedOff(logger);
            yield break;
        }

        WaxpeerOptions options = waxpeerOptions.CurrentValue;
        using HttpClient client = httpClientFactory.CreateClient(ConnectorName);
        string gameKey = shared.Games.TryGetValue(context.GameSlug, out ConnectorGameOptions? game) ? game.SourceGameKey : options.GameParameter;
        string path = $"v1/prices?game={Uri.EscapeDataString(gameKey)}";
        using HttpResponseMessage response = await client.GetAsync(new Uri(path, UriKind.Relative), cancellationToken);
        response.EnsureSuccessStatusCode();

        DateTime observedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        await using Stream body = await response.Content.ReadAsStreamAsync(cancellationToken);
        WaxpeerParseResult result = await WaxpeerResponseParser.ParseAsync(body, options.PriceDivisor, observedAtUtc, cancellationToken);

        LogPollParsed(logger, result.Observations.Count, result.SkippedRowCount);

        foreach (MarketplaceObservation observation in result.Observations)
        {
            yield return observation;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Waxpeer poll skipped: the connector is switched off")]
    private static partial void LogPollSkippedWhileSwitchedOff(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Waxpeer poll parsed {ObservationCount} observations and skipped {SkippedRowCount} rows")]
    private static partial void LogPollParsed(ILogger logger, int observationCount, int skippedRowCount);
}
