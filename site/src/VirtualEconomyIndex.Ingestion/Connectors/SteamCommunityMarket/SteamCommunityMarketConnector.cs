using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.SteamCommunityMarket;

/// <summary>
/// Slow, anonymous crawl of the public search endpoint (data sources section 2.10). The resume cursor is
/// <c>&lt;offset&gt;|&lt;pass start&gt;</c>, or <c>done|&lt;pass start&gt;</c> once a pass has ended. A request never carries a
/// cookie and never uses a Steam account.
/// </summary>
public sealed partial class SteamCommunityMarketConnector(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptionsMonitor<SteamCommunityMarketOptions> steamOptions,
    TimeProvider timeProvider,
    ILogger<SteamCommunityMarketConnector> logger) : IMarketplaceConnector, INamedConnector
{
    public const string DoneMarker = "done";

    private const char CursorSeparator = '|';

    public static string StaticConnectorName => "SteamCommunityMarket";

    public string ConnectorName => StaticConnectorName;

    public ConnectorCapabilities Capabilities { get; } = new(ReturnsCompleteSnapshot: false, RequiresItemList: false);

    public async IAsyncEnumerable<MarketplaceObservation> FetchAsync(
        ConnectorFetchContext context,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        ConnectorOptions options = connectorOptions.Get(ConnectorName);
        SteamCommunityMarketOptions steam = steamOptions.CurrentValue;
        DateTime now = timeProvider.GetUtcNow().UtcDateTime;

        (int offset, DateTime passStartedAtUtc) = ResolvePosition(context.ResumeCursor, now, options.PollingIntervalSeconds, out bool passIsFinished);
        if (passIsFinished)
        {
            LogPassWaiting(passStartedAtUtc, options.PollingIntervalSeconds);
            yield break;
        }

        string passStartText = passStartedAtUtc.ToString("O", CultureInfo.InvariantCulture);
        using HttpClient client = httpClientFactory.CreateClient(ConnectorName);

        while (true)
        {
            SteamCommunityMarketPage? page = await FetchPageAsync(client, context.SourceGameKey, offset, steam.PageSize, cancellationToken).ConfigureAwait(false);
            if (page is null)
            {
                yield break;
            }

            int nextOffset = offset + page.RawRowCount;
            bool finished = nextOffset >= page.TotalCount!.Value;
            if (page.RawRowCount == 0 && !finished)
            {
                LogEmptyPage(offset, page.TotalCount.Value);
                yield break;
            }

            string nextCursor = finished
                ? string.Concat(DoneMarker, CursorSeparator, passStartText)
                : string.Concat(nextOffset.ToString(CultureInfo.InvariantCulture), CursorSeparator, passStartText);

            LogPageRead(offset, page.Observations.Count, page.SkippedRowCount);
            foreach (MarketplaceObservation observation in page.Observations)
            {
                yield return observation with { NextResumeCursor = nextCursor };
            }

            if (finished)
            {
                yield break;
            }

            offset = nextOffset;
        }
    }

    /// <summary>
    /// A page with fewer than <paramref name="pageSize"/> rows before the reported total is requested once more and
    /// then accepted. Returns null when the run must end (<c>success</c> false or no total).
    /// </summary>
    private async Task<SteamCommunityMarketPage?> FetchPageAsync(HttpClient client, string appIdentifier, int offset, int pageSize, CancellationToken cancellationToken)
    {
        SteamCommunityMarketPage? page = await RequestPageAsync(client, appIdentifier, offset, pageSize, cancellationToken).ConfigureAwait(false);
        if (page is { TotalCount: { } total } && page.RawRowCount < pageSize && offset + page.RawRowCount < total)
        {
            LogShortPage(offset, page.RawRowCount, total);
            page = await RequestPageAsync(client, appIdentifier, offset, pageSize, cancellationToken).ConfigureAwait(false);
        }

        return page;
    }

    private async Task<SteamCommunityMarketPage?> RequestPageAsync(HttpClient client, string appIdentifier, int offset, int pageSize, CancellationToken cancellationToken)
    {
        string path = string.Create(
            CultureInfo.InvariantCulture,
            $"market/search/render/?appid={Uri.EscapeDataString(appIdentifier)}&norender=1&start={offset}&count={pageSize}&sort_column=name&sort_dir=asc&currency=1");

        // HTTP 429 and 403 surface here as ConnectorPausedException from the shared pause handler; the cursor of the
        // observations already yielded keeps the offset, so the next run resumes from it.
        using HttpResponseMessage response = await client.GetAsync(new Uri(path, UriKind.Relative), cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        await using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        DateTime observedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        SteamCommunityMarketPage page = await SteamCommunityMarketResponseParser.ParseAsync(stream, observedAtUtc, cancellationToken).ConfigureAwait(false);

        if (!page.Success || page.TotalCount is null)
        {
            LogUnsuccessfulResponse(offset);
            return null;
        }

        return page;
    }

    private static (int Offset, DateTime PassStartedAtUtc) ResolvePosition(string? cursor, DateTime now, int passIntervalSeconds, out bool passIsFinished)
    {
        passIsFinished = false;
        if (cursor is not null && cursor.Split(CursorSeparator) is [string positionText, string startText]
            && DateTime.TryParse(startText, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime passStart))
        {
            if (positionText == DoneMarker)
            {
                if (now - passStart < TimeSpan.FromSeconds(passIntervalSeconds))
                {
                    passIsFinished = true;
                    return (0, passStart);
                }
            }
            else if (int.TryParse(positionText, NumberStyles.None, CultureInfo.InvariantCulture, out int offset))
            {
                return (offset, passStart);
            }
        }

        return (0, now);
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Steam pass started at {PassStartedAtUtc:O} is younger than {PassIntervalSeconds} seconds; nothing requested.")]
    private partial void LogPassWaiting(DateTime passStartedAtUtc, int passIntervalSeconds);

    [LoggerMessage(Level = LogLevel.Information, Message = "Steam page at offset {Offset}: {ObservationCount} observations, {SkippedRowCount} rows skipped.")]
    private partial void LogPageRead(int offset, int observationCount, int skippedRowCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Steam page at offset {Offset} had {RowCount} rows before the total {TotalCount}; requesting it once more.")]
    private partial void LogShortPage(int offset, int rowCount, int totalCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Steam page at offset {Offset} was empty before the total {TotalCount}; the run ends and the offset is kept.")]
    private partial void LogEmptyPage(int offset, int totalCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Steam response at offset {Offset} was not successful or had no total; the run ends and the offset is kept.")]
    private partial void LogUnsuccessfulResponse(int offset);
}
