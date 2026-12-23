using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.HypixelSkyBlock;

/// <summary>
/// Prices of the Bazaar of Hypixel SkyBlock (EXP-051) from the public API of the server: one keyless request per poll for all
/// products. The price is the lowest sell offer, in SkyBlock Coins, never converted to money. The kill switch is
/// <c>Connectors:HypixelSkyBlock:Enabled</c>.
/// </summary>
public sealed partial class HypixelSkyBlockConnector(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<HypixelSkyBlockOptions> hypixelSkyBlockOptions,
    TimeProvider timeProvider,
    ILogger<HypixelSkyBlockConnector> logger) : IMarketplaceConnector, INamedConnector
{
    public static string StaticConnectorName => "HypixelSkyBlock";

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

        HypixelSkyBlockOptions options = hypixelSkyBlockOptions.CurrentValue;
        using HttpClient client = httpClientFactory.CreateClient(ConnectorName);
        using HttpResponseMessage response = await client.GetAsync(new Uri(options.BazaarPath, UriKind.Relative), cancellationToken);
        response.EnsureSuccessStatusCode();
        await using Stream body = await response.Content.ReadAsStreamAsync(cancellationToken);
        DateTime observedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        IReadOnlyList<MarketplaceObservation> observations = await HypixelSkyBlockResponseParser.ParseAsync(body, options, observedAtUtc, cancellationToken);

        LogPollParsed(logger, observations.Count);
        foreach (MarketplaceObservation observation in observations)
        {
            yield return observation;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Hypixel SkyBlock poll skipped: the connector is switched off")]
    private static partial void LogPollSkippedWhileSwitchedOff(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Hypixel SkyBlock poll parsed {ObservationCount} prices")]
    private static partial void LogPollParsed(ILogger logger, int observationCount);
}
