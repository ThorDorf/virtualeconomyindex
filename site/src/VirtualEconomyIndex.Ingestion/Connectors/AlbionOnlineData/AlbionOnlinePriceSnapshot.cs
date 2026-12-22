using System.Collections.Concurrent;
using System.Globalization;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Ingestion.Connectors.AlbionOnlineData;

/// <summary>
/// The current prices of all items in all cities. One request covers every city, so the first city that is polled reads them and the
/// others share them. A round that is cut short keeps the answers it has, and the next poll asks only for the rest. A singleton.
/// </summary>
public sealed class AlbionOnlinePriceSnapshot(
    IHttpClientFactory httpClientFactory,
    AlbionOnlineItemList itemList,
    IOptionsMonitor<AlbionOnlineDataOptions> dataOptions,
    TimeProvider timeProvider) : IDisposable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly ConcurrentDictionary<string, IReadOnlyList<AlbionOnlinePrice>> answers = new(StringComparer.Ordinal);
    private ILookup<string, AlbionOnlinePrice>? pricesByCity;
    private DateTimeOffset roundStartedAt;

    /// <summary>The prices in one city that a player has seen.</summary>
    public async Task<IReadOnlyList<AlbionOnlinePrice>> GetPricesAsync(string city, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            AlbionOnlineDataOptions options = dataOptions.CurrentValue;
            DateTimeOffset now = timeProvider.GetUtcNow();
            if (now - roundStartedAt >= TimeSpan.FromMinutes(options.SnapshotLifetimeMinutes))
            {
                answers.Clear();
                pricesByCity = null;
                roundStartedAt = now;
            }

            pricesByCity ??= await ReadAsync(options, cancellationToken);
            return [.. pricesByCity[city]];
        }
        finally
        {
            gate.Release();
        }
    }

    public void Dispose() => gate.Dispose();

    private async Task<ILookup<string, AlbionOnlinePrice>> ReadAsync(AlbionOnlineDataOptions options, CancellationToken cancellationToken)
    {
        IEnumerable<string> identifiers = itemList.Items.SelectMany(item => item.Enchantments.Select(item.GetExternalIdentifier));
        string cities = string.Join(',', options.Cities.Values.Select(Uri.EscapeDataString));
        using HttpClient client = httpClientFactory.CreateClient(options.RequestConnectorName);
        await Parallel.ForEachAsync(
            AlbionOnlineRequestGroups.Create(identifiers, options.MaximumIdentifierCharacters).Where(group => !answers.ContainsKey(group)),
            new ParallelOptions { MaxDegreeOfParallelism = options.ParallelRequests, CancellationToken = cancellationToken },
            async (group, token) =>
            {
                string path = string.Format(CultureInfo.InvariantCulture, options.PricesPath, group, cities);
                using HttpResponseMessage response = await client.GetAsync(new Uri(path, UriKind.Relative), HttpCompletionOption.ResponseHeadersRead, token);
                response.EnsureSuccessStatusCode();
                await using Stream body = await response.Content.ReadAsStreamAsync(token);
                answers[group] = await AlbionOnlineDataResponseParser.ParsePricesAsync(body, token);
            });

        ILookup<string, AlbionOnlinePrice> prices = answers.Values.SelectMany(answer => answer).ToLookup(price => price.City, StringComparer.Ordinal);
        answers.Clear();
        return prices;
    }
}
