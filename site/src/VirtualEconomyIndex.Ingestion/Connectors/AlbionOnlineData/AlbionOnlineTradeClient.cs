using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Ingestion.Connectors.AlbionOnlineData;

/// <inheritdoc cref="IAlbionOnlineTradeClient"/>
public sealed class AlbionOnlineTradeClient(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<AlbionOnlineDataOptions> dataOptions,
    TimeProvider timeProvider) : IAlbionOnlineTradeClient
{
    public async Task<IReadOnlyDictionary<string, IReadOnlyList<SourceDailyPoint>>> GetDailySeriesAsync(
        IReadOnlyList<string> itemIdentifiers, DateOnly firstDay, CancellationToken cancellationToken)
    {
        AlbionOnlineDataOptions options = dataOptions.CurrentValue;
        string cities = string.Join(',', options.Cities.Values.Select(Uri.EscapeDataString));
        DateOnly today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        using HttpClient client = httpClientFactory.CreateClient(options.RequestConnectorName);
        Dictionary<string, IReadOnlyList<SourceDailyPoint>> series = new(StringComparer.Ordinal);
        foreach (string group in AlbionOnlineRequestGroups.Create(itemIdentifiers, options.MaximumIdentifierCharacters))
        {
            string path = string.Format(CultureInfo.InvariantCulture, options.TradesPath, group, cities, FormatDay(firstDay), FormatDay(today));
            using HttpResponseMessage response = await client.GetAsync(new Uri(path, UriKind.Relative), HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();
            await using Stream body = await response.Content.ReadAsStreamAsync(cancellationToken);
            foreach ((string item, IReadOnlyList<SourceDailyPoint> points) in await AlbionOnlineDataResponseParser.ParseTradesAsync(body, options.CurrencyCode, cancellationToken))
            {
                series[item] = points;
            }
        }

        return series;
    }

    private static string FormatDay(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
