using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Ingestion.History.Contract;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.History.CsFloatHistory;

/// <summary>
/// The daily average sale price and sale count of one Counter-Strike 2 variant from CSFloat's public history graph,
/// which needs no key (MIN-4, DATA-4). The endpoint is not in CSFloat's documentation; the path was found on the live
/// site (see the README). The graph has no window statistics, so <see cref="GetWindowStatisticsAsync"/> returns nothing.
/// </summary>
public sealed partial class CsFloatHistoryClient(
    IHttpClientFactory httpClientFactory,
    ILogger<CsFloatHistoryClient> logger) : ISourceHistoryClient, INamedConnector
{
    public static string StaticConnectorName => "CsFloatHistory";

    public string SourceName => StaticConnectorName;

    public bool SupportsPerItemSeries => true;

    // The graph serves Counter-Strike 2 items only and takes no game parameter, so the game slug is not sent.
    public async Task<IReadOnlyList<SourceDailyPoint>> GetDailySeriesAsync(string gameSlug, string marketHashName, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(marketHashName);

        string relativeAddress = $"api/v1/history/{Uri.EscapeDataString(marketHashName)}/graph";

        using HttpClient client = httpClientFactory.CreateClient(SourceName);
        using HttpRequestMessage request = new(HttpMethod.Get, new Uri(relativeAddress, UriKind.Relative));

        using HttpResponseMessage response = await client
            .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        await using Stream responseStream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        CsFloatHistoryParseResult result = await CsFloatHistoryResponseParser
            .ParseAsync(responseStream, cancellationToken)
            .ConfigureAwait(false);

        LogParsed(result.Points.Count, result.SkippedRowCount);
        return result.Points;
    }

    public Task<IReadOnlyList<SourceWindowStatistic>> GetWindowStatisticsAsync(string gameSlug, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<SourceWindowStatistic>>([]);

    [LoggerMessage(Level = LogLevel.Information, Message = "CSFloat history graph parsed: {PointCount} daily points, {SkippedRowCount} rows skipped.")]
    private partial void LogParsed(int pointCount, int skippedRowCount);
}
