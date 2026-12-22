using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Ingestion.Connectors.RuneScapeWiki;

/// <inheritdoc cref="IRuneScapeWikiItemClient"/>
public sealed class RuneScapeWikiItemClient(IHttpClientFactory httpClientFactory, IOptionsMonitor<RuneScapeWikiOptions> options, TimeProvider timeProvider)
    : IRuneScapeWikiItemClient
{
    public async Task<IReadOnlyList<RuneScapeWikiItem>> GetItemsAsync(CancellationToken cancellationToken)
    {
        await using Stream body = await GetAsync(options.CurrentValue.MappingPath, cancellationToken);
        return await RuneScapeWikiResponseParser.ParseItemsAsync(body, cancellationToken);
    }

    public async Task<IReadOnlyList<SourceDailyPoint>> GetDailySeriesAsync(int itemIdentifier, CancellationToken cancellationToken)
    {
        RuneScapeWikiOptions settings = options.CurrentValue;
        string path = settings.DailySeriesPath.Replace("{0}", itemIdentifier.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
        await using Stream body = await GetAsync(path, cancellationToken);

        // The current day is not finished, so its average would still change.
        DateOnly today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        IReadOnlyList<SourceDailyPoint> points = await RuneScapeWikiResponseParser.ParseDailySeriesAsync(body, settings.CurrencyCode, cancellationToken);
        return [.. points.Where(point => point.Date < today)];
    }

    private async Task<Stream> GetAsync(string path, CancellationToken cancellationToken)
    {
        using HttpClient client = httpClientFactory.CreateClient(RuneScapeWikiConnector.StaticConnectorName);
        using HttpResponseMessage response = await client.GetAsync(new Uri(path, UriKind.Relative), cancellationToken);
        response.EnsureSuccessStatusCode();
        return new MemoryStream(await response.Content.ReadAsByteArrayAsync(cancellationToken), writable: false);
    }
}
