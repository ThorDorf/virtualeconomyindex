using System.Net.Http.Headers;
using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Ingestion.Shared;

using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Ingestion.History.SkinportSalesHistory;

/// <summary>
/// Skinport's sales statistics for every item of a game in one call (decision DATA-10, data sources section 2.3).
/// There is no per-item series.
/// </summary>
public sealed partial class SkinportSalesHistoryClient(
    IHttpClientFactory httpClientFactory,
    ILogger<SkinportSalesHistoryClient> logger) : ISourceHistoryClient, INamedConnector
{
    /// <summary>Documented request parameter: prices are requested in United States dollars, so no conversion is needed.</summary>
    private const string RequestedCurrencyCode = "USD";

    public static string StaticConnectorName => "SkinportSalesHistory";

    public string SourceName => StaticConnectorName;

    public bool SupportsPerItemSeries => false;

    public Task<IReadOnlyList<SourceDailyPoint>> GetDailySeriesAsync(string gameSlug, string marketHashName, CancellationToken cancellationToken) =>
        throw new NotSupportedException("Skinport sales history has no per-item daily series.");

    // The game argument is the source game key sent as app_id (730 for Counter-Strike 2).
    public async Task<IReadOnlyList<SourceWindowStatistic>> GetWindowStatisticsAsync(string gameSlug, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(gameSlug);

        string relativeAddress = $"v1/sales/history?app_id={Uri.EscapeDataString(gameSlug)}&currency={RequestedCurrencyCode}";

        using HttpClient client = httpClientFactory.CreateClient(SourceName);
        using HttpRequestMessage request = new(HttpMethod.Get, new Uri(relativeAddress, UriKind.Relative));

        // Without "br" Skinport answers HTTP 406. The shared handler decompresses Brotli.
        request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue("br"));

        using HttpResponseMessage response = await client
            .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        await using Stream responseStream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        SkinportSalesHistoryParseResult result = await SkinportSalesHistoryResponseParser
            .ParseAsync(responseStream, cancellationToken)
            .ConfigureAwait(false);

        LogParsed(result.Statistics.Count, result.SkippedRowCount);
        return result.Statistics;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Skinport sales history parsed: {StatisticCount} window statistics, {SkippedRowCount} rows skipped.")]
    private partial void LogParsed(int statisticCount, int skippedRowCount);
}
