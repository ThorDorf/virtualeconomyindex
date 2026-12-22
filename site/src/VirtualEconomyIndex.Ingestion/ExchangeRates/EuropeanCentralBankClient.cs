using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.ExchangeRates;

/// <summary>
/// Downloads the European Central Bank reference-rate files (data sources section 2.11). The connector's kill switch
/// <c>Connectors:EuropeanCentralBank:Enabled</c> is honoured here: when it is off, no request is sent and no rates are
/// returned, so the rates already stored stay in use.
/// </summary>
public sealed partial class EuropeanCentralBankClient(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    ILogger<EuropeanCentralBankClient> logger) : IExchangeRateSource
{
    public const string ConnectorName = "EuropeanCentralBank";

    private const string LatestFileName = "eurofxref-daily.xml";
    private const string LastNinetyDaysFileName = "eurofxref-hist-90d.xml";
    private const string FullHistoryFileName = "eurofxref-hist.xml";

    public Task<IReadOnlyList<EuroReferenceRate>> GetLatestAsync(CancellationToken cancellationToken) =>
        GetRatesAsync(LatestFileName, cancellationToken);

    public Task<IReadOnlyList<EuroReferenceRate>> GetLast90DaysAsync(CancellationToken cancellationToken) =>
        GetRatesAsync(LastNinetyDaysFileName, cancellationToken);

    public Task<IReadOnlyList<EuroReferenceRate>> GetFullHistoryAsync(CancellationToken cancellationToken) =>
        GetRatesAsync(FullHistoryFileName, cancellationToken);

    private async Task<IReadOnlyList<EuroReferenceRate>> GetRatesAsync(string fileName, CancellationToken cancellationToken)
    {
        if (!connectorOptions.Get(ConnectorName).Enabled)
        {
            LogDisabled(ConnectorName);
            return [];
        }

        using HttpClient client = httpClientFactory.CreateClient(ConnectorName);
        using HttpResponseMessage response = await client.GetAsync(fileName, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using Stream responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        EuropeanCentralBankParseResult result = await EuropeanCentralBankResponseParser.ParseAsync(responseStream, cancellationToken);
        LogDownloaded(fileName, result.Rates.Count, result.SkippedRowCount);
        return result.Rates;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "The {ConnectorName} source is disabled; no rates were requested.")]
    private partial void LogDisabled(string connectorName);

    [LoggerMessage(Level = LogLevel.Information, Message = "Read {FileName}: {RateCount} rates, {SkippedRowCount} malformed rows skipped.")]
    private partial void LogDownloaded(string fileName, int rateCount, int skippedRowCount);
}
