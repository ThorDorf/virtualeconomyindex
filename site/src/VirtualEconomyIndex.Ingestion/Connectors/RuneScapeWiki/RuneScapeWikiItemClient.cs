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

    public async Task<RuneScapeWikiRecentTrades?> GetRecentTradesAsync(string connectorName, CancellationToken cancellationToken)
    {
        string path = options.Get(connectorName).RecentTradesPath;
        if (path.Length == 0)
        {
            return null;
        }

        await using Stream body = await GetAsync(connectorName, path, cancellationToken);
        return await RuneScapeWikiResponseParser.ParseRecentTradesAsync(body, cancellationToken);
    }

    public async Task<IReadOnlyDictionary<int, RuneScapeWikiHourPrices>> GetHourPricesAsync(string connectorName, DateTime hourStartUtc, CancellationToken cancellationToken)
    {
        long seconds = new DateTimeOffset(DateTime.SpecifyKind(hourStartUtc, DateTimeKind.Utc)).ToUnixTimeSeconds();
        string path = options.Get(connectorName).HourTradesPath.Replace("{0}", seconds.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        await using Stream body = await GetAsync(connectorName, path, cancellationToken);
        return await RuneScapeWikiResponseParser.ParseHourPricesAsync(body, hourStartUtc, cancellationToken);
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

    public Task<IReadOnlyList<SourceDailyPoint>> GetGuideSeriesAsync(string connectorName, int itemIdentifier, CancellationToken cancellationToken) =>
        GetGuidePricesAsync(connectorName, options.Get(connectorName).GuideSeriesUrl, itemIdentifier, cancellationToken);

    public Task<IReadOnlyList<SourceDailyPoint>> GetGuideHistoryAsync(string connectorName, int itemIdentifier, CancellationToken cancellationToken) =>
        GetGuidePricesAsync(connectorName, options.Get(connectorName).GuideHistoryUrl, itemIdentifier, cancellationToken);

    public async Task<IReadOnlyDictionary<int, decimal>> GetLatestGuidePricesAsync(string connectorName, IReadOnlyList<int> itemIdentifiers, CancellationToken cancellationToken)
    {
        RuneScapeWikiOptions settings = options.Get(connectorName);
        if (settings.LatestGuidePricesUrl.Length == 0 || itemIdentifiers.Count == 0)
        {
            return new Dictionary<int, decimal>();
        }

        string items = Uri.EscapeDataString(string.Join(settings.LatestGuidePricesSeparator, itemIdentifiers.Select(identifier => identifier.ToString(CultureInfo.InvariantCulture))));
        await using Stream body = await GetAsync(connectorName, settings.LatestGuidePricesUrl.Replace("{0}", items, StringComparison.Ordinal), cancellationToken);
        return await RuneScapeWikiResponseParser.ParseLatestGuidePricesAsync(body, cancellationToken);
    }

    private async Task<IReadOnlyList<SourceDailyPoint>> GetGuidePricesAsync(string connectorName, string address, int itemIdentifier, CancellationToken cancellationToken)
    {
        if (address.Length == 0)
        {
            return [];
        }

        string item = itemIdentifier.ToString(CultureInfo.InvariantCulture);
        await using Stream body = await GetAsync(connectorName, address.Replace("{0}", item, StringComparison.Ordinal), cancellationToken);
        return await RuneScapeWikiResponseParser.ParseGuideSeriesAsync(body, item, options.Get(connectorName).CurrencyCode, cancellationToken);
    }

    private async Task<Stream> GetAsync(string connectorName, string path, CancellationToken cancellationToken)
    {
        using HttpClient client = httpClientFactory.CreateClient(connectorName);
        using HttpResponseMessage response = await client.GetAsync(new Uri(path, UriKind.RelativeOrAbsolute), cancellationToken);
        response.EnsureSuccessStatusCode();
        return new MemoryStream(await response.Content.ReadAsByteArrayAsync(cancellationToken), writable: false);
    }
}
