using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Ingestion.Connectors.EveSwaggerInterface;

/// <inheritdoc cref="IEveItemClient"/>
public sealed class EveItemClient(
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<EveSwaggerInterfaceOptions> interfaceOptions,
    TimeProvider timeProvider) : IEveItemClient
{
    private (IReadOnlyList<EveItem> Items, DateTimeOffset ReadAt)? lastList;

    /// <summary>The source answers at most this many names per request.</summary>
    private const int NamesPerRequest = 1000;

    public async Task<IReadOnlyList<EveItem>> GetItemsAsync(CancellationToken cancellationToken)
    {
        if (lastList is { } last && timeProvider.GetUtcNow() - last.ReadAt < TimeSpan.FromHours(interfaceOptions.CurrentValue.ItemListLifetimeHours))
        {
            return last.Items;
        }

        IReadOnlyList<EveItem> items = await ReadItemsAsync(cancellationToken);
        lastList = (items, timeProvider.GetUtcNow());
        return items;
    }

    private async Task<IReadOnlyList<EveItem>> ReadItemsAsync(CancellationToken cancellationToken)
    {
        EveSwaggerInterfaceOptions options = interfaceOptions.CurrentValue;
        using HttpClient client = httpClientFactory.CreateClient(options.TradeHubs.Keys.Order(StringComparer.Ordinal).First());
        int[] groupIdentifiers = await client.GetFromJsonAsync<int[]>(new Uri(options.MarketGroupsPath, UriKind.Relative), cancellationToken) ?? [];
        ConcurrentDictionary<int, MarketGroup> groups = [];
        await Parallel.ForEachAsync(
            groupIdentifiers,
            new ParallelOptions { MaxDegreeOfParallelism = options.ParallelRequests, CancellationToken = cancellationToken },
            async (identifier, token) =>
            {
                string path = string.Format(CultureInfo.InvariantCulture, options.MarketGroupPath, identifier);
                groups[identifier] = await client.GetFromJsonAsync<MarketGroup>(new Uri(path, UriKind.Relative), token)
                    ?? throw new HttpRequestException($"Market group {identifier} is empty.");
            });

        Dictionary<int, string> names = [];
        foreach (int[] batch in groups.Values.SelectMany(group => group.Types).Distinct().Order().Chunk(NamesPerRequest))
        {
            using HttpResponseMessage response = await client.PostAsJsonAsync(new Uri(options.NamesPath, UriKind.Relative), batch, cancellationToken);
            response.EnsureSuccessStatusCode();
            foreach (EntityName name in await response.Content.ReadFromJsonAsync<EntityName[]>(cancellationToken) ?? [])
            {
                names[name.Identifier] = name.Name;
            }
        }

        return [.. groups.Values
            .SelectMany(group => group.Types.Select(type => (Type: type, Group: group)))
            .Where(entry => names.ContainsKey(entry.Type))
            .DistinctBy(entry => entry.Type)
            .OrderBy(entry => entry.Type)
            .Select(entry => new EveItem(entry.Type, names[entry.Type].Trim(), FindTop(entry.Group, groups).Name.Trim(), entry.Group.Name.Trim()))];
    }

    public async Task<IReadOnlyList<SourceDailyPoint>> GetDailySeriesAsync(string connectorName, int itemIdentifier, CancellationToken cancellationToken)
    {
        EveSwaggerInterfaceOptions options = interfaceOptions.CurrentValue;
        string path = string.Format(CultureInfo.InvariantCulture, options.HistoryPath, options.TradeHubs[connectorName].RegionIdentifier, itemIdentifier);
        using HttpClient client = httpClientFactory.CreateClient(connectorName);
        using HttpResponseMessage response = await client.GetAsync(new Uri(path, UriKind.Relative), cancellationToken);
        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
        {
            return [];
        }

        response.EnsureSuccessStatusCode();
        await using Stream body = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await EveSwaggerInterfaceResponseParser.ParseHistoryAsync(body, options.CurrencyCode, cancellationToken);
    }

    private static MarketGroup FindTop(MarketGroup group, ConcurrentDictionary<int, MarketGroup> groups)
    {
        // The number of steps is limited, so that a circle in the answer cannot hold the job.
        for (int step = 0; step < groups.Count && group.ParentIdentifier is { } parent && groups.TryGetValue(parent, out MarketGroup? above); step++)
        {
            group = above;
        }

        return group;
    }

    private sealed record MarketGroup(
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("parent_group_id")] int? ParentIdentifier,
        [property: JsonPropertyName("types")] IReadOnlyList<int> Types);

    private sealed record EntityName(
        [property: JsonPropertyName("id")] int Identifier,
        [property: JsonPropertyName("name")] string Name);
}
