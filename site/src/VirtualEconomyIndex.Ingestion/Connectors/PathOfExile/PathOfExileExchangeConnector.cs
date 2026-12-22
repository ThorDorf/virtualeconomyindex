using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.PathOfExile;

/// <summary>
/// Prices of the in-game currency exchange of Path of Exile or Path of Exile 2 (EXP-032), from the hourly trades their publisher
/// makes public without a key: one observation per item of the configured league. The price is what was paid on average in the last
/// hour with trades, in the reference currency of the game, never converted to money. The kill switch is
/// <c>Connectors:&lt;ConnectorName&gt;:Enabled</c>.
/// </summary>
public abstract partial class PathOfExileExchangeConnector(
    string connectorName,
    IPathOfExileExchangeClient client,
    PathOfExileHourStore hourStore,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<PathOfExileOptions> pathOfExileOptions,
    TimeProvider timeProvider,
    ILogger logger) : IMarketplaceConnector
{
    public string ConnectorName => connectorName;

    /// <summary>Not a complete list: until all hours of the window are read, a missing item may still have trades.</summary>
    public ConnectorCapabilities Capabilities { get; } = new(ReturnsCompleteSnapshot: false, RequiresItemList: false);

    public async IAsyncEnumerable<MarketplaceObservation> FetchAsync(
        ConnectorFetchContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!connectorOptions.Get(ConnectorName).Enabled)
        {
            LogPollSkippedWhileSwitchedOff(logger, ConnectorName);
            yield break;
        }

        PathOfExileOptions options = pathOfExileOptions.Get(ConnectorName);
        DateTime observedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        DateTime currentHourUtc = observedAtUtc.Date.AddHours(observedAtUtc.Hour);
        IReadOnlyList<PathOfExileHour> hours = await ReadWindowAsync(options, currentHourUtc, cancellationToken);
        if (hours.Count == 0 || hours[0].StartsAtUtc < currentHourUtc.AddHours(-options.MaximumHoursBehind))
        {
            // The source answers but publishes nothing new. Old prices must not look observed now, so they run out.
            LogSourceBehind(logger, ConnectorName, options.MaximumHoursBehind);
            yield break;
        }

        bool isWindowComplete = hours.Count >= options.WindowHours - 1;
        LogPollRead(logger, ConnectorName, hours.Count, options.League);

        // Newest hour first, so the first price of an item is its latest.
        Dictionary<string, (decimal Price, long Volume)> items = new(StringComparer.Ordinal);
        foreach ((string identifier, PathOfExileTrades trades) in hours.SelectMany(hour => hour.Items))
        {
            items[identifier] = items.TryGetValue(identifier, out (decimal Price, long Volume) known)
                ? (known.Price, known.Volume + trades.Volume)
                : (trades.Price, trades.Volume);
        }

        foreach ((string identifier, (decimal price, long volume)) in items)
        {
            yield return new MarketplaceObservation(

                // The source has no names. Items are matched by identifier; this name only appears in logs.
                MarketHashName: $"{ConnectorName} item {identifier}",
                ExternalItemIdentifier: identifier,
                LowestPrice: price,
                CurrencyCode: options.CurrencyCode,
                Quantity: null,
                MedianPrice: null,
                HighestBuyOrderPrice: null,
                SalesCountLast24Hours: isWindowComplete ? (int)Math.Min(volume, int.MaxValue) : null,
                ListingUrl: null,
                ObservedAtUtc: observedAtUtc,
                NextResumeCursor: null);
        }
    }

    /// <summary>The published hours of the window, newest first; requests the missing ones up to the limit of one poll.</summary>
    private async Task<IReadOnlyList<PathOfExileHour>> ReadWindowAsync(PathOfExileOptions options, DateTime currentHourUtc, CancellationToken cancellationToken)
    {
        DateTime firstHourUtc = currentHourUtc.AddHours(-options.WindowHours);
        HashSet<DateTime> known = [.. hourStore.Read(ConnectorName, options.League, firstHourUtc).Select(hour => hour.StartsAtUtc)];
        int requests = 0;
        for (DateTime hour = currentHourUtc.AddHours(-1); hour >= firstHourUtc && requests < options.MaximumHoursPerPoll; hour = hour.AddHours(-1))
        {
            if (known.Contains(hour))
            {
                continue;
            }

            requests++;

            // The newest hour may not be published yet; the next poll asks again.
            try
            {
                if (await client.GetHourAsync(ConnectorName, hour, cancellationToken) is { } trades)
                {
                    hourStore.Add(ConnectorName, trades);
                }
            }
            catch (HttpRequestException exception) when (hour < currentHourUtc.AddHours(-1))
            {
                // One old hour that the source no longer has must not hold back the prices of newer hours.
                LogHourSkipped(logger, exception, ConnectorName, hour);
            }
        }

        return hourStore.Read(ConnectorName, options.League, firstHourUtc);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{ConnectorName} poll skipped: the connector is switched off")]
    private static partial void LogPollSkippedWhileSwitchedOff(ILogger logger, string connectorName);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{ConnectorName} has published no hour in the last {MaximumHoursBehind} hours; no prices are passed on")]
    private static partial void LogSourceBehind(ILogger logger, string connectorName, int maximumHoursBehind);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{ConnectorName} hour {Hour} could not be read and is skipped in this poll")]
    private static partial void LogHourSkipped(ILogger logger, Exception exception, string connectorName, DateTime hour);

    [LoggerMessage(Level = LogLevel.Information, Message = "{ConnectorName} poll has {HourCount} hours of the league {League}")]
    private static partial void LogPollRead(ILogger logger, string connectorName, int hourCount, string league);
}
