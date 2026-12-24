using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.RuneScapeWiki;

/// <summary>
/// Old School RuneScape prices of the RuneScape wiki (EXP-009): two keyless requests per poll, all items each, one
/// observation per item. The instant-buy price is what a buyer pays now, so it is the lowest price; the instant-sell price is
/// the highest buy order. RuneScape 3 is <see cref="RuneScape3WikiConnector"/>. Prices stay in the game's own currency. The kill switch is <c>Connectors:RuneScapeWiki:Enabled</c>.
/// </summary>
public partial class RuneScapeWikiConnector(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<RuneScapeWikiOptions> runeScapeWikiOptions,
    TimeProvider timeProvider,
    ILogger<RuneScapeWikiConnector> logger) : IMarketplaceConnector, INamedConnector
{
    public static string StaticConnectorName => "RuneScapeWiki";

    public virtual string ConnectorName => StaticConnectorName;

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

        RuneScapeWikiOptions options = runeScapeWikiOptions.Get(ConnectorName);
        using HttpClient client = httpClientFactory.CreateClient(ConnectorName);
        IReadOnlyDictionary<int, RuneScapeWikiLatestPrice> prices = await ReadAsync(client, options.LatestPath, RuneScapeWikiResponseParser.ParseLatestAsync, cancellationToken);
        IReadOnlyDictionary<int, int>? volumes = await ReadVolumesAsync(client, options.DailyVolumePath, cancellationToken);

        DateTime observedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        DateTime oldestTradeUtc = observedAtUtc.AddHours(-options.MaximumPriceAgeHours);
        LogPollParsed(logger, prices.Count, volumes?.Count ?? 0);

        foreach ((int identifier, RuneScapeWikiLatestPrice price) in prices)
        {
            string externalIdentifier = identifier.ToString(CultureInfo.InvariantCulture);
            yield return new MarketplaceObservation(

                // The price list has no names. Items are matched by identifier; this name only appears in logs.
                MarketHashName: $"{ConnectorName} item {externalIdentifier}",
                ExternalItemIdentifier: externalIdentifier,
                LowestPrice: price.HighTimeUtc >= oldestTradeUtc ? price.High : null,
                CurrencyCode: options.CurrencyCode,
                Quantity: null,
                MedianPrice: null,
                HighestBuyOrderPrice: price.LowTimeUtc >= oldestTradeUtc ? price.Low : null,
                SalesCountLast24Hours: volumes is null ? null : volumes.GetValueOrDefault(identifier),
                ListingUrl: options.ItemUrlTemplate.Replace("{0}", externalIdentifier, StringComparison.Ordinal),
                ObservedAtUtc: observedAtUtc,
                NextResumeCursor: null);
        }
    }

    /// <summary>The volumes complete the prices but are not needed for them, so a failed request only leaves them out.</summary>
    private async Task<IReadOnlyDictionary<int, int>?> ReadVolumesAsync(HttpClient client, string path, CancellationToken cancellationToken)
    {
        try
        {
            return await ReadAsync(client, path, RuneScapeWikiResponseParser.ParseVolumesAsync, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException)
        {
            LogVolumesMissing(logger, exception);
            return null;
        }
    }

    private static async Task<TResult> ReadAsync<TResult>(
        HttpClient client,
        string path,
        Func<Stream, CancellationToken, Task<TResult>> parse,
        CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await client.GetAsync(new Uri(path, UriKind.Relative), cancellationToken);
        response.EnsureSuccessStatusCode();
        await using Stream body = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await parse(body, cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "RuneScape wiki poll skipped: the connector is switched off")]
    private static partial void LogPollSkippedWhileSwitchedOff(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "RuneScape wiki poll parsed {PriceCount} prices and {VolumeCount} volumes")]
    private static partial void LogPollParsed(ILogger logger, int priceCount, int volumeCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "RuneScape wiki poll has no volumes: the request failed")]
    private static partial void LogVolumesMissing(ILogger logger, Exception exception);
}
