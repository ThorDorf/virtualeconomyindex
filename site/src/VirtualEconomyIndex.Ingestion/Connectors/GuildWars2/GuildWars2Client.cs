using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Ingestion.Connectors.GuildWars2;

/// <summary>The best offers of an item, in copper; null where nobody offers.</summary>
public sealed record GuildWars2Offers(string ItemIdentifier, decimal? LowestSellOffer, decimal? HighestBuyOrder);

/// <summary>An item as the API of the game describes it.</summary>
public sealed record GuildWars2ItemFacts(int Identifier, string Name, string Type, string Rarity, int Level, int VendorValue);

/// <summary>What players bought of an item from the offers of others, as DataWars2 derives it from the changes of the offers.</summary>
public sealed record GuildWars2Sales(string ItemIdentifier, int SoldLastDay, decimal ValueLastSevenDays);

/// <summary>
/// Reads the API of the game for prices and item facts, and DataWars2 for what the game does not publish: sales and history.
/// Both need no key. Each host has its own rate limit and pause (<c>Connectors:GuildWars2</c>, <c>Connectors:DataWars2</c>).
/// </summary>
public sealed class GuildWars2Client(IHttpClientFactory httpClientFactory, IOptionsMonitor<GuildWars2Options> options)
{
    public const string HistoryClientName = "DataWars2";

    /// <summary>The offers of at most <see cref="GuildWars2Options.ItemsPerRequest"/> items. An item the trading post does not know is left out.</summary>
    public async Task<IReadOnlyList<GuildWars2Offers>> GetOffersAsync(IReadOnlyList<string> itemIdentifiers, CancellationToken cancellationToken)
    {
        using var document = await ReadAsync(GuildWars2Connector.StaticConnectorName, Fill(options.CurrentValue.PricesPath, itemIdentifiers), cancellationToken);
        return
        [
            .. Rows(document).Where(row => row.TryGetProperty("id", out _)).Select(row => new GuildWars2Offers(
                Identifier(row, "id"),
                BestOffer(row, "sells"),
                BestOffer(row, "buys"))),
        ];
    }

    /// <summary>The facts of any number of items, in batches. An item without a name is left out.</summary>
    public async Task<IReadOnlyList<GuildWars2ItemFacts>> GetItemsAsync(IReadOnlyList<string> itemIdentifiers, CancellationToken cancellationToken)
    {
        var settings = options.CurrentValue;
        var items = new List<GuildWars2ItemFacts>();
        foreach (var batch in itemIdentifiers.Chunk(settings.ItemsPerRequest))
        {
            using var document = await ReadAsync(GuildWars2Connector.StaticConnectorName, Fill(settings.ItemsPath, batch), cancellationToken);
            items.AddRange(Rows(document).Select(ReadItem).OfType<GuildWars2ItemFacts>());
        }

        return items;
    }

    /// <summary>The sales of every item that can be traded.</summary>
    public async Task<IReadOnlyList<GuildWars2Sales>> GetSalesAsync(CancellationToken cancellationToken)
    {
        using var document = await ReadAsync(HistoryClientName, options.CurrentValue.SalesPath, cancellationToken);
        return
        [
            .. Rows(document).Where(row => row.TryGetProperty("id", out _)).Select(row => new GuildWars2Sales(
                Identifier(row, "id"),
                Count(row, "1d_sell_sold") ?? 0,
                Number(row, "7d_sell_value") ?? 0m)),
        ];
    }

    /// <summary>The average lowest offer and the sales of each day from <paramref name="firstDay"/> on, by item. An unfinished day is included.</summary>
    public async Task<IReadOnlyDictionary<string, IReadOnlyList<SourceDailyPoint>>> GetDailySeriesAsync(
        IReadOnlyList<string> itemIdentifiers,
        DateOnly firstDay,
        CancellationToken cancellationToken)
    {
        var settings = options.CurrentValue;

        // The source leaves the given day itself out.
        var path = Fill(settings.DailySeriesPath, itemIdentifiers)
            .Replace("{1}", firstDay.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), StringComparison.Ordinal);
        using var document = await ReadAsync(HistoryClientName, path, cancellationToken);
        var series = new Dictionary<string, IReadOnlyList<SourceDailyPoint>>(StringComparer.Ordinal);
        foreach (var rows in Rows(document).Where(row => row.TryGetProperty("itemID", out _)).GroupBy(row => Identifier(row, "itemID")))
        {
            series[rows.Key] =
            [
                .. rows.Select(row => ReadDay(row, settings.CurrencyCode)).OfType<SourceDailyPoint>().OrderBy(point => point.Date),
            ];
        }

        return series;
    }

    private static GuildWars2ItemFacts? ReadItem(JsonElement row)
    {
        var name = Text(row, "name")?.Trim();
        return Count(row, "id") is { } identifier && !string.IsNullOrEmpty(name)
            ? new GuildWars2ItemFacts(identifier, name, Text(row, "type") ?? string.Empty, Text(row, "rarity") ?? string.Empty, Count(row, "level") ?? 0, Count(row, "vendor_value") ?? 0)
            : null;
    }

    private static SourceDailyPoint? ReadDay(JsonElement row, string currencyCode)
    {
        return DateTimeOffset.TryParse(Text(row, "date"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var day)
            && Number(row, "sell_price_avg") is { } price and > 0m
            ? new SourceDailyPoint(DateOnly.FromDateTime(day.UtcDateTime), "AverageSale", price, currencyCode, Count(row, "sell_sold") ?? 0)
            : null;
    }

    private static decimal? BestOffer(JsonElement row, string side) =>
        row.TryGetProperty(side, out var offers) && offers.ValueKind == JsonValueKind.Object && Count(offers, "quantity") > 0 && Number(offers, "unit_price") is { } price and > 0m ? price : null;

    private static string Fill(string path, IReadOnlyList<string> itemIdentifiers) =>
        path.Replace("{0}", string.Join(',', itemIdentifiers), StringComparison.Ordinal);

    /// <summary>An answer 404 means that the source knows none of the asked items.</summary>
    private async Task<JsonDocument> ReadAsync(string clientName, string path, CancellationToken cancellationToken)
    {
        using var client = httpClientFactory.CreateClient(clientName);
        using var response = await client.GetAsync(new Uri(path, UriKind.Relative), cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return JsonDocument.Parse("[]");
        }

        response.EnsureSuccessStatusCode();
        await using var body = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
    }

    private static IEnumerable<JsonElement> Rows(JsonDocument document) => document.RootElement.ValueKind == JsonValueKind.Array
        ? document.RootElement.EnumerateArray().Where(row => row.ValueKind == JsonValueKind.Object)
        : throw new HttpRequestException("The answer about Guild Wars 2 items is not a list.");

    private static string Identifier(JsonElement row, string name) => row.GetProperty(name).ToString();

    private static string? Text(JsonElement row, string name) =>
        row.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static decimal? Number(JsonElement row, string name) =>
        row.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out var number) ? number : null;

    private static int? Count(JsonElement row, string name) =>
        Number(row, name) is { } number ? (int)Math.Clamp(number, 0m, int.MaxValue) : null;
}
