using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Ingestion.Connectors.RuneScapeWiki;

/// <inheritdoc cref="IRuneScapeWikiItemClient"/>
public sealed class RuneScapeWikiItemClient(IHttpClientFactory httpClientFactory, IOptionsMonitor<RuneScapeWikiOptions> options, TimeProvider timeProvider)
    : IRuneScapeWikiItemClient
{
    public async Task<IReadOnlyList<RuneScapeWikiItem>> GetItemsAsync(string connectorName, CancellationToken cancellationToken)
    {
        await using Stream body = await GetAsync(connectorName, options.Get(connectorName).MappingPath, cancellationToken);
        return await RuneScapeWikiResponseParser.ParseItemsAsync(body, cancellationToken);
    }

    public async Task<RuneScapeWikiDailyTrades> GetDailyTradesAsync(string connectorName, CancellationToken cancellationToken)
    {
        await using Stream body = await GetAsync(connectorName, options.Get(connectorName).DailyVolumePath, cancellationToken);
        return await RuneScapeWikiResponseParser.ParseDailyTradesAsync(body, cancellationToken);
    }

    public async Task<RuneScapeWikiDailyTrades> GetDailyTradesOfDayAsync(string connectorName, DateOnly day, CancellationToken cancellationToken)
    {
        RuneScapeWikiOptions settings = options.Get(connectorName);
        long seconds = new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).ToUnixTimeSeconds();
        string path = settings.DayTradesPath.Replace("{0}", seconds.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        await using Stream body = await GetAsync(connectorName, path, cancellationToken);
        RuneScapeWikiDailyTrades trades = await RuneScapeWikiResponseParser.ParseDailyTradesAsync(body, cancellationToken);
        return trades.Day == day ? trades : throw new HttpRequestException("The RuneScape wiki answered with the trades of another day.");
    }

    public async Task<IReadOnlyList<SourceDailyPoint>> GetDailySeriesAsync(string connectorName, int itemIdentifier, CancellationToken cancellationToken)
    {
        RuneScapeWikiOptions settings = options.Get(connectorName);
        string path = settings.DailySeriesPath.Replace("{0}", itemIdentifier.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        await using Stream body = await GetAsync(connectorName, path, cancellationToken);

        // The current day is not finished, so its average would still change.
        DateOnly today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        IReadOnlyList<SourceDailyPoint> points = await RuneScapeWikiResponseParser.ParseDailySeriesAsync(body, settings.CurrencyCode, cancellationToken);
        return [.. points.Where(point => point.Date < today)];
    }

    public async Task<IReadOnlyList<SourceDailyPoint>> GetGuideSeriesAsync(string connectorName, int itemIdentifier, CancellationToken cancellationToken)
    {
        RuneScapeWikiOptions settings = options.Get(connectorName);
        if (settings.GuideSeriesUrl.Length == 0)
        {
            return [];
        }

        string item = itemIdentifier.ToString(CultureInfo.InvariantCulture);
        await using Stream body = await GetAsync(connectorName, settings.GuideSeriesUrl.Replace("{0}", item, StringComparison.Ordinal), cancellationToken);
        return await RuneScapeWikiResponseParser.ParseGuideSeriesAsync(body, item, settings.CurrencyCode, cancellationToken);
    }

    private async Task<Stream> GetAsync(string connectorName, string path, CancellationToken cancellationToken)
    {
        using HttpClient client = httpClientFactory.CreateClient(connectorName);
        using HttpResponseMessage response = await client.GetAsync(new Uri(path, UriKind.RelativeOrAbsolute), cancellationToken);
        response.EnsureSuccessStatusCode();
        return new MemoryStream(await response.Content.ReadAsByteArrayAsync(cancellationToken), writable: false);
    }
}
