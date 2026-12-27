using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Ingestion.Connectors.RuneScapeWiki;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Pages.Games.LiveExchange;

/// <summary>
/// Keeps the newest five minutes in memory. They are fetched when somebody looks and newer ones must exist, so there is at most
/// one request to the source per five minutes and none while nobody is there.
/// </summary>
public sealed partial class LiveExchangeFeed(
    IRuneScapeWikiItemClient itemClient,
    IServiceScopeFactory scopeFactory,
    IItemImageUrlProvider imageUrls,
    IOptions<LiveExchangeOptions> options,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    TimeProvider timeProvider,
    ILogger<LiveExchangeFeed> logger) : IDisposable
{
    private static readonly TimeSpan Length = TimeSpan.FromMinutes(5);
    private readonly SemaphoreSlim gate = new(1, 1);
    private LiveExchangeSnapshot? current;
    private DateTime nextFetchUtc;

    /// <summary>The newest five minutes, or null when the source gave none lately.</summary>
    public async Task<LiveExchangeSnapshot?> GetAsync(CancellationToken cancellationToken)
    {
        if (!connectorOptions.Get(options.Value.ConnectorName).Enabled)
        {
            return null;
        }

        // While one visitor waits for the source, the others get the minutes that are here.
        if (NowUtc >= nextFetchUtc && await gate.WaitAsync(current is null ? Timeout.InfiniteTimeSpan : TimeSpan.Zero, cancellationToken))
        {
            try
            {
                if (NowUtc >= nextFetchUtc)
                {
                    await FetchAsync(cancellationToken);
                }
            }
            finally
            {
                gate.Release();
            }
        }

        return current is { } snapshot && NowUtc - snapshot.StartUtc <= TimeSpan.FromMinutes(options.Value.MaximumAgeMinutes) ? snapshot : null;
    }

    public void Dispose() => gate.Dispose();

    private DateTime NowUtc => timeProvider.GetUtcNow().UtcDateTime;

    private async Task FetchAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(settings.FetchTimeoutSeconds));
        try
        {
            if (await itemClient.GetRecentTradesAsync(settings.ConnectorName, timeout.Token) is { } trades && trades.StartUtc != current?.StartUtc)
            {
                // While the game is down for an update hardly anything is traded: the minutes before stay.
                var next = await BuildAsync(trades, timeout.Token);
                if (current is null || next.Sales.Count >= settings.MinimumSaleCount)
                {
                    current = next;
                }
            }
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            LogFetchFailed(exception);
        }

        var retryUtc = NowUtc.AddSeconds(settings.RetrySeconds);
        var newerUtc = current?.StartUtc.Add(2 * Length).AddSeconds(settings.PublishDelaySeconds) ?? retryUtc;
        nextFetchUtc = newerUtc > retryUtc ? newerUtc : retryUtc;
    }

    private async Task<LiveExchangeSnapshot> BuildAsync(RuneScapeWikiRecentTrades recent, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var trades = recent.Trades
            .Select(trade => (Identifier: trade.ItemIdentifier.ToString(CultureInfo.InvariantCulture), Trade: trade))
            .OrderByDescending(entry => entry.Trade.AveragePrice * entry.Trade.Volume)
            .ToList();
        var candidates = trades.Take(settings.MaximumSaleCount).ToList();
        await using var scope = scopeFactory.CreateAsyncScope();
        var items = await scope.ServiceProvider.GetRequiredService<IMarketplaceItemsQuery>()
            .GetAsync(settings.GameSlug, settings.MarketplaceSlug, [.. candidates.Select(entry => entry.Identifier)], cancellationToken);
        var sales = new List<LiveExchangeSale>();
        foreach (var (identifier, trade) in candidates)
        {
            if (items.TryGetValue(identifier, out var item) && item.ImageSourceUrl is { } picture && imageUrls.HasPicture(picture))
            {
                sales.Add(new LiveExchangeSale(item.Name, picture, item.PagePath, trade.AveragePrice, trade.Volume));
            }
        }

        var bond = trades.FirstOrDefault(entry => entry.Identifier == settings.BondIdentifier).Trade;
        return new LiveExchangeSnapshot(recent.StartUtc, trades.Sum(entry => entry.Trade.AveragePrice * entry.Trade.Volume), sales, bond?.AveragePrice ?? current?.CoinsPerBond);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The trades of the last five minutes could not be fetched; the page shows the ones before.")]
    private partial void LogFetchFailed(Exception exception);
}
