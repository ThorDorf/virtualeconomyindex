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

    /// <summary>The list as far as it is read: the items of the pages so far and the row after which the next one starts.</summary>
    private PartialList? partialList;

    public async Task<IReadOnlyList<UniversalisItem>?> GetItemsAsync(DateTime stopAtUtc, CancellationToken cancellationToken)
    {
        UniversalisOptions options = universalisOptions.CurrentValue;
        TimeSpan lifetime = TimeSpan.FromHours(options.ItemListLifetimeHours);
        if (lastList is { } last && timeProvider.GetUtcNow() - last.ReadAt < lifetime)
        {
            return last.Items;
        }

        PartialList? partial = partialList;
        if (partial is null || timeProvider.GetUtcNow() - partial.StartedAt >= lifetime)
        {
            await using Stream marketableBody = await GetAsync(options.DataCentres.Keys.Order(StringComparer.Ordinal).First(), options.MarketableItemsPath, cancellationToken);
            partial = new PartialList([.. await UniversalisResponseParser.ParseMarketableItemsAsync(marketableBody, cancellationToken)], [], 0, timeProvider.GetUtcNow());
        }

        while (partial.LastRow is { } previous)
        {
            partialList = partial;
            if (timeProvider.GetUtcNow().UtcDateTime >= stopAtUtc)
            {
                return null;
            }

            string path = string.Format(CultureInfo.InvariantCulture, xivApiOptions.CurrentValue.ItemsPath, previous);
            await using Stream body = await GetAsync(XivApiOptions.ConnectorName, path, cancellationToken);
            (IReadOnlyList<UniversalisItem> page, int? lastRow) = await XivApiResponseParser.ParseItemsAsync(body, cancellationToken);
            if (lastRow <= previous)
            {
                partialList = null;
                throw new HttpRequestException("The XIVAPI item sheet repeats a page.");
            }

            partial = partial with
            {
                LastRow = lastRow,
                Items = [.. partial.Items, .. page
                    .Where(item => partial.Marketable.Contains(item.Identifier))
                    .Select(item => xivApiOptions.CurrentValue.ItemsOfManyColours.Contains(item.Identifier) ? item with { ColourHex = null, IsMetallicColour = false } : item)],
            };
        }

        partialList = null;
        lastList = (partial.Items, timeProvider.GetUtcNow());
        return partial.Items;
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

    private sealed record PartialList(HashSet<int> Marketable, IReadOnlyList<UniversalisItem> Items, int? LastRow, DateTimeOffset StartedAt);
}
