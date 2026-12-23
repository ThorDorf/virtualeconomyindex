using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Polly;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.GuildWars2;

/// <summary>
/// Guild Wars 2 trading post prices (EXP-028): the items of the catalogue, 200 per request, each poll all of them. The lowest
/// sell offer is what a buyer pays now. Prices stay in copper, the smallest coin of the game, as the source gives them: a price in gold would lose its copper where prices are rounded to two decimals. The kill switch is <c>Connectors:GuildWars2:Enabled</c>.
/// </summary>
public sealed partial class GuildWars2Connector(
    GuildWars2Client client,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<GuildWars2Options> options,
    TimeProvider timeProvider,
    ILogger<GuildWars2Connector> logger) : IMarketplaceConnector, INamedConnector
{
    public static string StaticConnectorName => "GuildWars2";

    public string ConnectorName => StaticConnectorName;

    public ConnectorCapabilities Capabilities { get; } = new(ReturnsCompleteSnapshot: false, RequiresItemList: true);

    public async IAsyncEnumerable<MarketplaceObservation> FetchAsync(
        ConnectorFetchContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!connectorOptions.Get(ConnectorName).Enabled || context.RequestedExternalItemIdentifiers is not { Count: > 0 } itemIdentifiers)
        {
            yield break;
        }

        var settings = options.CurrentValue;
        var sales = await ReadSalesAsync(cancellationToken);
        foreach (var batch in itemIdentifiers.Chunk(settings.ItemsPerRequest))
        {
            foreach (var offers in await client.GetOffersAsync(batch, cancellationToken))
            {
                yield return new MarketplaceObservation(
                    // Items are matched by identifier; this name only appears in logs.
                    MarketHashName: $"Guild Wars 2 item {offers.ItemIdentifier}",
                    ExternalItemIdentifier: offers.ItemIdentifier,
                    LowestPrice: offers.LowestSellOffer,
                    CurrencyCode: settings.CurrencyCode,

                    // The offered quantity is millions for a material, which would count as listed value.
                    Quantity: null,
                    MedianPrice: null,
                    HighestBuyOrderPrice: offers.HighestBuyOrder,
                    SalesCountLast24Hours: sales is null ? null : sales.GetValueOrDefault(offers.ItemIdentifier),
                    ListingUrl: null,
                    ObservedAtUtc: timeProvider.GetUtcNow().UtcDateTime,
                    NextResumeCursor: null);
            }
        }
    }

    /// <summary>The sales complete the prices but are not needed for them, so a failed or slow request only leaves them out.</summary>
    private async Task<IReadOnlyDictionary<string, int>?> ReadSalesAsync(CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(options.CurrentValue.SalesTimeoutSeconds));
        try
        {
            return (await client.GetSalesAsync(limit.Token))
                .DistinctBy(item => item.ItemIdentifier, StringComparer.Ordinal)
                .ToDictionary(item => item.ItemIdentifier, item => item.SoldLastDay, StringComparer.Ordinal);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or ConnectorPausedException or ExecutionRejectedException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            LogSalesMissing(logger, exception);
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Guild Wars 2 poll has no sales: the request failed")]
    private static partial void LogSalesMissing(ILogger logger, Exception exception);
}
