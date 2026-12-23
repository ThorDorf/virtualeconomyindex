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

    /// <summary>The groups read so far. There are about two thousand, so a step that is cut short leaves them to the next one.</summary>
    private readonly ConcurrentDictionary<int, MarketGroup> readGroups = [];

    /// <summary>The source answers at most this many names per request.</summary>
    private const int NamesPerRequest = 1000;

    public async Task<IReadOnlyList<EveItem>?> GetItemsAsync(DateTime stopAtUtc, CancellationToken cancellationToken)
    {
        if (lastList is { } last && timeProvider.GetUtcNow() - last.ReadAt < TimeSpan.FromHours(interfaceOptions.CurrentValue.ItemListLifetimeHours))
        {
            return last.Items;
        }

        if (await ReadItemsAsync(stopAtUtc, cancellationToken) is not { } items)
        {
            return null;
        }

        lastList = (items, timeProvider.GetUtcNow());
        readGroups.Clear();
        return items;
    }

    private async Task<IReadOnlyList<EveItem>?> ReadItemsAsync(DateTime stopAtUtc, CancellationToken cancellationToken)
    {
        EveSwaggerInterfaceOptions options = interfaceOptions.CurrentValue;
        using HttpClient client = httpClientFactory.CreateClient(options.TradeHubs.Keys.Order(StringComparer.Ordinal).First());
        int[] groupIdentifiers = await client.GetFromJsonAsync<int[]>(new Uri(options.MarketGroupsPath, UriKind.Relative), cancellationToken) ?? [];
        await Parallel.ForEachAsync(
            groupIdentifiers.Where(identifier => !readGroups.ContainsKey(identifier)),
            new ParallelOptions { MaxDegreeOfParallelism = options.ParallelRequests, CancellationToken = cancellationToken },
            async (identifier, token) =>
            {
                if (timeProvider.GetUtcNow().UtcDateTime >= stopAtUtc)
                {
                    return;
                }

                string path = string.Format(CultureInfo.InvariantCulture, options.MarketGroupPath, identifier);
                MarketGroup group = await client.GetFromJsonAsync<MarketGroup>(new Uri(path, UriKind.Relative), token)
                    ?? throw new HttpRequestException($"Market group {identifier} is empty.");
                string? configuredName = options.MarketGroupNames.GetValueOrDefault(identifier.ToString(CultureInfo.InvariantCulture));
                readGroups[identifier] = string.IsNullOrWhiteSpace(group.Name) && configuredName is not null ? group with { Name = configuredName } : group;
            });

        if (groupIdentifiers.Any(identifier => !readGroups.ContainsKey(identifier)))
        {
            return null;
        }

        Dictionary<int, string> names = [];
        foreach (int[] batch in readGroups.Values.SelectMany(group => group.Types).Distinct().Order().Chunk(NamesPerRequest))
        {
            // The source refuses a body without a length, which is how a JSON body is sent unless it is written first.
            using JsonContent content = JsonContent.Create(batch);
            await content.LoadIntoBufferAsync(cancellationToken);
            using HttpResponseMessage response = await client.PostAsync(new Uri(options.NamesPath, UriKind.Relative), content, cancellationToken);
            response.EnsureSuccessStatusCode();
            foreach (EntityName name in await response.Content.ReadFromJsonAsync<EntityName[]>(cancellationToken) ?? [])
            {
                names[name.Identifier] = name.Name;
            }
        }

        return [.. readGroups.Values
            .SelectMany(group => group.Types.Select(type => (Type: type, Group: group)))
            .Where(entry => names.ContainsKey(entry.Type))
            .DistinctBy(entry => entry.Type)
            .OrderBy(entry => entry.Type)
            .Select(entry => new EveItem(entry.Type, names[entry.Type].Trim(), FindTop(entry.Group, readGroups).Name.Trim(), entry.Group.Name.Trim()))];
    }

    public async Task<IReadOnlyList<SourceDailyPoint>> GetDailySeriesAsync(string connectorName, int itemIdentifier, CancellationToken cancellationToken)
    {
        EveSwaggerInterfaceOptions options = interfaceOptions.CurrentValue;
        int region = options.GlobalMarket.ConnectorName == connectorName && options.GlobalMarket.ItemIdentifiers.Contains(itemIdentifier)
            ? options.GlobalMarket.RegionIdentifier
            : options.TradeHubs[connectorName].RegionIdentifier;
        string path = string.Format(CultureInfo.InvariantCulture, options.HistoryPath, region, itemIdentifier);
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
        // A group without a name cannot be a category, so the one below it is taken.
        // The number of steps is limited, so that a circle in the answer cannot hold the job.
        for (int step = 0; step < groups.Count && group.ParentIdentifier is { } parent && groups.TryGetValue(parent, out MarketGroup? above) && !string.IsNullOrWhiteSpace(above.Name); step++)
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
