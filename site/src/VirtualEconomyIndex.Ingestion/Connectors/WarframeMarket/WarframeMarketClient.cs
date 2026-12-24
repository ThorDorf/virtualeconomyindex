using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Ingestion.Connectors.WarframeMarket;

/// <summary>An item as warframe.market lists it.</summary>
/// <param name="Slug">Its key in every path.</param>
/// <param name="Name">The English name.</param>
/// <param name="Tags">What it is, for example "prime" and "set".</param>
/// <param name="MaximumRank">The highest rank of a mod or an arcane.</param>
/// <param name="Picture">The path of its picture on warframe.market, or null.</param>
public sealed record WarframeMarketItem(string Slug, string Name, IReadOnlyList<string> Tags, int? MaximumRank, string? Picture = null);

/// <summary>The best orders of an item, in platinum; null where nobody offers.</summary>
public sealed record WarframeMarketOffers(decimal? LowestSellOrder, decimal? HighestBuyOrder);

/// <summary>What was traded of an item on one day.</summary>
/// <param name="Name">The English name of the item.</param>
/// <param name="Rank">The rank of a mod or an arcane.</param>
/// <param name="AveragePrice">The average price, weighted by the number of trades.</param>
/// <param name="Volume">The number of units.</param>
public sealed record WarframeDailyTrade(string Name, int? Rank, decimal AveragePrice, int Volume);

/// <summary>
/// Reads warframe.market for items and prices, and relics.run, which keeps the daily figures of warframe.market, for history.
/// Neither needs a key. The names of the players in the orders are never read out of a response.
/// </summary>
public sealed class WarframeMarketClient(IHttpClientFactory httpClientFactory, IOptionsMonitor<WarframeMarketOptions> options)
{
    public const string HistoryClientName = "RelicsRun";

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    /// <summary>Every item with one price per rank. An item with other versions (a relic, a fish), stars or charges is left out, because its price is not one price.</summary>
    public async Task<IReadOnlyList<WarframeMarketItem>> GetItemsAsync(CancellationToken cancellationToken)
    {
        var items = await ReadAsync<Answer<List<ItemRow>>>(WarframeMarketConnector.StaticConnectorName, options.CurrentValue.ItemsPath, cancellationToken);
        return
        [
            .. (items?.Data ?? [])
                .Where(item => !string.IsNullOrEmpty(item.Slug) && !string.IsNullOrWhiteSpace(item.Texts?.English?.Name) && item is { Subtypes: not { Count: > 0 }, MaximumAmberStars: null, MaximumCyanStars: null, MaximumCharges: null })
                .Select(item => new WarframeMarketItem(item.Slug!, item.Texts!.English!.Name!.Trim(), item.Tags ?? [], item.MaximumRank > 0 ? item.MaximumRank : null, item.Texts.English.Icon)),
        ];
    }

    /// <summary>The parts of a set, without the set itself.</summary>
    public async Task<IReadOnlyList<WarframeSetPart>> GetSetPartsAsync(string slug, CancellationToken cancellationToken)
    {
        var set = await ReadAsync<Answer<SetRow>>(WarframeMarketConnector.StaticConnectorName, Fill(options.CurrentValue.SetPath, slug), cancellationToken);
        return
        [
            .. (set?.Data?.Items ?? [])
                .Where(item => !item.IsSet && !string.IsNullOrEmpty(item.Slug) && item.Slug != slug)
                .Select(item => new WarframeSetPart(item.Slug!, Math.Max(1, item.QuantityInSet ?? 1))),
        ];
    }

    /// <summary>The best orders of an item, for one rank when it has ranks.</summary>
    public async Task<WarframeMarketOffers> GetOffersAsync(string slug, int? rank, CancellationToken cancellationToken)
    {
        var settings = options.CurrentValue;
        var path = Fill(settings.OrdersPath, slug) + (rank is { } number ? Fill(settings.RankQuery, number.ToString(CultureInfo.InvariantCulture)) : string.Empty);
        var orders = (await ReadAsync<Answer<OrdersRow>>(WarframeMarketConnector.StaticConnectorName, path, cancellationToken))?.Data;
        return new WarframeMarketOffers(
            (orders?.Sell ?? []).Where(order => order.Platinum > 0m).Min(order => (decimal?)order.Platinum),
            (orders?.Buy ?? []).Where(order => order.Platinum > 0m).Max(order => (decimal?)order.Platinum));
    }

    /// <summary>The trades of every item on one day; null while the day is not published.</summary>
    public async Task<IReadOnlyList<WarframeDailyTrade>?> GetDailyTradesAsync(DateOnly day, CancellationToken cancellationToken)
    {
        var path = Fill(options.CurrentValue.DailyTradesPath, day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        var rows = await ReadAsync<Dictionary<string, List<TradeRow>>>(HistoryClientName, path, cancellationToken);
        return rows is null
            ? null
            :
            [
                .. rows.SelectMany(item => item.Value
                    .Where(row => row is { OrderType: "closed", Subtype: null, AveragePrice: > 0m })
                    .Select(row => new WarframeDailyTrade(item.Key, row.Rank, row.AveragePrice!.Value, (int)Math.Clamp(row.Volume ?? 0m, 0m, int.MaxValue)))),
            ];
    }

    private static string Fill(string path, string value) => path.Replace("{0}", Uri.EscapeDataString(value), StringComparison.Ordinal);

    /// <summary>An answer 404 means that the source does not know the item or the day.</summary>
    private async Task<T?> ReadAsync<T>(string clientName, string path, CancellationToken cancellationToken)
        where T : class
    {
        using var client = httpClientFactory.CreateClient(clientName);
        using var response = await client.GetAsync(new Uri(path, UriKind.Relative), HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        await using var body = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonSerializer.DeserializeAsync<T>(body, SerializerOptions, cancellationToken);
    }

    private sealed record Answer<T>(T? Data);

    private sealed record ItemRow(
        string? Slug,
        List<string>? Tags,
        [property: JsonPropertyName("maxRank")] int? MaximumRank,
        List<string>? Subtypes,
        [property: JsonPropertyName("maxAmberStars")] int? MaximumAmberStars,
        [property: JsonPropertyName("maxCyanStars")] int? MaximumCyanStars,
        [property: JsonPropertyName("maxCharges")] int? MaximumCharges,
        [property: JsonPropertyName("setRoot")] bool? IsSetRoot,
        int? QuantityInSet,
        [property: JsonPropertyName("i18n")] TextsRow? Texts)
    {
        public bool IsSet => IsSetRoot == true;
    }

    private sealed record TextsRow([property: JsonPropertyName("en")] TextRow? English);

    private sealed record TextRow(string? Name, string? Icon);

    private sealed record SetRow(List<ItemRow>? Items);

    private sealed record OrdersRow(List<OrderRow>? Sell, List<OrderRow>? Buy);

    private sealed record OrderRow(decimal Platinum);

    private sealed record TradeRow(
        decimal? Volume,
        [property: JsonPropertyName("wa_price")] decimal? AveragePrice,
        [property: JsonPropertyName("mod_rank")] int? Rank,
        string? Subtype,
        [property: JsonPropertyName("order_type")] string? OrderType);
}
