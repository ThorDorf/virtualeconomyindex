using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Ingestion.Connectors.Universalis;

/// <inheritdoc cref="IUniversalisItemClient"/>
public sealed class UniversalisItemClient(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<UniversalisOptions> universalisOptions,
    IOptionsMonitor<XivApiOptions> xivApiOptions,
    TimeProvider timeProvider) : IUniversalisItemClient
{
    private (IReadOnlyList<UniversalisItem> Items, DateTimeOffset ReadAt)? lastList;

    public async Task<IReadOnlyList<UniversalisItem>> GetItemsAsync(CancellationToken cancellationToken)
    {
        UniversalisOptions options = universalisOptions.CurrentValue;
        if (lastList is { } last && timeProvider.GetUtcNow() - last.ReadAt < TimeSpan.FromHours(options.ItemListLifetimeHours))
        {
            return last.Items;
        }

        await using Stream marketableBody = await GetAsync(options.DataCentres.Keys.Order(StringComparer.Ordinal).First(), options.MarketableItemsPath, cancellationToken);
        HashSet<int> marketable = [.. await UniversalisResponseParser.ParseMarketableItemsAsync(marketableBody, cancellationToken)];

        List<UniversalisItem> items = [];
        int? lastRow = 0;
        while (lastRow is { } previous)
        {
            string path = string.Format(CultureInfo.InvariantCulture, xivApiOptions.CurrentValue.ItemsPath, previous);
            await using Stream body = await GetAsync(XivApiOptions.ConnectorName, path, cancellationToken);
            (IReadOnlyList<UniversalisItem> page, lastRow) = await XivApiResponseParser.ParseItemsAsync(body, cancellationToken);
            items.AddRange(page
                .Where(item => marketable.Contains(item.Identifier))
                .Select(item => xivApiOptions.CurrentValue.ItemsOfManyColours.Contains(item.Identifier) ? item with { ColourHex = null, IsMetallicColour = false } : item));
            if (lastRow <= previous)
            {
                throw new HttpRequestException("The XIVAPI item sheet repeats a page.");
            }
        }

        lastList = (items, timeProvider.GetUtcNow());
        return items;
    }

    public async Task<IReadOnlyDictionary<UniversalisItemKey, IReadOnlyList<SourceDailyPoint>>> GetDailySalesAsync(
        string connectorName, IReadOnlyCollection<int> itemIdentifiers, int days, CancellationToken cancellationToken)
    {
        UniversalisOptions options = universalisOptions.CurrentValue;
        string path = string.Format(
            CultureInfo.InvariantCulture,
            options.SalesPath,
            options.DataCentres[connectorName],
            string.Join(',', itemIdentifiers),
            (long)TimeSpan.FromDays(days).TotalSeconds);
        await using Stream body = await GetAsync(connectorName, path, cancellationToken);
        DateOnly today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        return await UniversalisResponseParser.ParseDailySalesAsync(body, options.CurrencyCode, today, cancellationToken);
    }

    private async Task<Stream> GetAsync(string clientName, string path, CancellationToken cancellationToken)
    {
        using HttpClient client = httpClientFactory.CreateClient(clientName);
        using HttpResponseMessage response = await client.GetAsync(new Uri(path, UriKind.Relative), cancellationToken);
        response.EnsureSuccessStatusCode();
        return new MemoryStream(await response.Content.ReadAsByteArrayAsync(cancellationToken), writable: false);
    }
}
