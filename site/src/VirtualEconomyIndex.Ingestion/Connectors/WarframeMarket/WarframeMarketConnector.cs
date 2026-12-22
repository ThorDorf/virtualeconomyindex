using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.WarframeMarket;

/// <summary>
/// Warframe prices from warframe.market (EXP-034): the lowest sell order of a player who is online, in platinum. The source
/// answers one item per request, so a poll asks for <see cref="WarframeMarketOptions.ItemsPerPoll"/> items and the cursor, the last
/// identifier, lets the next poll go on from there. An item without a readable answer waits for its next turn. The kill switch is <c>Connectors:WarframeMarket:Enabled</c>.
/// </summary>
public sealed partial class WarframeMarketConnector(
    WarframeMarketClient client,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<WarframeMarketOptions> options,
    TimeProvider timeProvider,
    ILogger<WarframeMarketConnector> logger) : IMarketplaceConnector, INamedConnector
{
    private const char RankSeparator = ':';

    public static string StaticConnectorName => "WarframeMarket";

    public string ConnectorName => StaticConnectorName;

    public ConnectorCapabilities Capabilities { get; } = new(ReturnsCompleteSnapshot: false, RequiresItemList: true);

    /// <summary>The identifier of an item, or of one rank of it: "arcane_energize:5".</summary>
    public static string GetIdentifier(string slug, int? rank) =>
        rank is { } number ? string.Create(CultureInfo.InvariantCulture, $"{slug}{RankSeparator}{number}") : slug;

    public async IAsyncEnumerable<MarketplaceObservation> FetchAsync(
        ConnectorFetchContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!connectorOptions.Get(ConnectorName).Enabled || context.RequestedExternalItemIdentifiers is not { Count: > 0 } requested)
        {
            yield break;
        }

        // In a fixed order, because the list itself is ordered by traded value, which changes between two polls.
        var ordered = requested.Order(StringComparer.Ordinal).ToList();
        var next = ordered.FindIndex(identifier => string.CompareOrdinal(identifier, context.ResumeCursor) > 0);
        var settings = options.CurrentValue;
        var answered = 0;
        Exception? failure = null;
        foreach (var identifier in ordered.Skip(Math.Max(0, next)).Take(settings.ItemsPerPoll))
        {
            var parts = identifier.Split(RankSeparator);
            WarframeMarketOffers offers;
            try
            {
                offers = await client.GetOffersAsync(parts[0], parts.Length > 1 ? int.Parse(parts[1], CultureInfo.InvariantCulture) : null, cancellationToken);
            }
            catch (Exception exception) when (exception is HttpRequestException or JsonException)
            {
                LogFailed(exception, identifier);
                failure = exception;
                continue;
            }

            answered++;
            yield return new MarketplaceObservation(
                // Items are matched by identifier; this name only appears in logs.
                MarketHashName: $"Warframe item {identifier}",
                ExternalItemIdentifier: identifier,
                LowestPrice: offers.LowestSellOrder,
                CurrencyCode: settings.CurrencyCode,
                Quantity: null,
                MedianPrice: null,
                HighestBuyOrderPrice: offers.HighestBuyOrder,
                SalesCountLast24Hours: null,
                ListingUrl: null,
                ObservedAtUtc: timeProvider.GetUtcNow().UtcDateTime,
                NextResumeCursor: identifier);
        }

        if (answered == 0 && failure is not null)
        {
            throw new HttpRequestException("No item had a readable answer.", failure, (failure as HttpRequestException)?.StatusCode);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "No readable answer about the price of {Identifier}.")]
    private partial void LogFailed(Exception exception, string identifier);
}
