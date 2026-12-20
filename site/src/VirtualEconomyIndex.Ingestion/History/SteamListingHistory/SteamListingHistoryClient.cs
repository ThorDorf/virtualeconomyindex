using Microsoft.Extensions.Logging;
using System.Net;
using VirtualEconomyIndex.Ingestion.History.Contract;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.History.SteamListingHistory;

/// <summary>
/// The full daily median sale price and sale count of one item, read from the public listing page that any visitor sees
/// without logging in (decisions DATA-4 and DATA-10). No cookie is ever sent. Prices are returned in the currency of the
/// page, unconverted; the import converts euro prices at the rate of their own day (DATA-7).
/// </summary>
public sealed partial class SteamListingHistoryClient(
    IHttpClientFactory httpClientFactory,
    ILogger<SteamListingHistoryClient> logger) : ISourceHistoryClient, INamedConnector
{
    public static string StaticConnectorName => "SteamListingHistory";

    public string SourceName => StaticConnectorName;

    public bool SupportsPerItemSeries => true;

    /// <summary>The primary handler of the client: the shared one, with the cookie container switched off.</summary>
    public static SocketsHttpHandler CreatePrimaryHandler() => new()
    {
        AutomaticDecompression = DecompressionMethods.All,
        UseCookies = false,
    };

    // The game argument is the source game key placed in the address (730 for Counter-Strike 2), as for Skinport.
    public async Task<IReadOnlyList<SourceDailyPoint>> GetDailySeriesAsync(string gameSlug, string marketHashName, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(gameSlug);
        ArgumentException.ThrowIfNullOrWhiteSpace(marketHashName);

        string relativeAddress = $"market/listings/{Uri.EscapeDataString(gameSlug)}/{Uri.EscapeDataString(marketHashName)}";

        using HttpClient client = httpClientFactory.CreateClient(SourceName);
        using HttpRequestMessage request = new(HttpMethod.Get, new Uri(relativeAddress, UriKind.Relative));

        using HttpResponseMessage response = await client
            .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        string pageText = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        SteamListingHistoryParseResult result = SteamListingHistoryPageParser.Parse(pageText);

        LogParsed(result.Points.Count, result.SkippedPointCount, result.CurrencyCode ?? "unknown");
        return result.Points;
    }

    /// <summary>The listing page has no statistics for a whole game: there is nothing to return.</summary>
    public Task<IReadOnlyList<SourceWindowStatistic>> GetWindowStatisticsAsync(string gameSlug, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<SourceWindowStatistic>>([]);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Steam listing history parsed: {PointCount} daily points, {SkippedPointCount} points skipped, currency {CurrencyCode}.")]
    private partial void LogParsed(int pointCount, int skippedPointCount, string currencyCode);
}
