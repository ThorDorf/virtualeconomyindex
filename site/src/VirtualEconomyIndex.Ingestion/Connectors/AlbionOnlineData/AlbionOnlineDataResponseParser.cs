using System.Globalization;
using System.Text.Json;
using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Ingestion.Connectors.AlbionOnlineData;

/// <summary>Reads the responses of the Albion Online Data Project. Pure: a stream in, records out.</summary>
internal static class AlbionOnlineDataResponseParser
{
    /// <summary>One price per item and city that has a sell order. The source answers 0, dated in the year 1, for one that nobody has seen.</summary>
    public static async Task<IReadOnlyList<AlbionOnlinePrice>> ParsePricesAsync(Stream body, CancellationToken cancellationToken)
    {
        using JsonDocument document = await ReadArrayAsync(body, cancellationToken);
        List<AlbionOnlinePrice> prices = [];
        foreach (JsonElement row in document.RootElement.EnumerateArray())
        {
            if (ReadText(row, "item_id") is { } item
                && ReadText(row, "city") is { } city
                && ReadNumber(row, "sell_price_min") is { } sellPrice and > 0m
                && ReadTime(row, "sell_price_min_date") is { } sellSeenAt)
            {
                decimal? buyPrice = ReadNumber(row, "buy_price_max") is { } price and > 0m ? price : null;
                prices.Add(new AlbionOnlinePrice(item, city, sellPrice, sellSeenAt, buyPrice, buyPrice is null ? null : ReadTime(row, "buy_price_max_date")));
            }
        }

        return prices;
    }

    /// <summary>
    /// The trades of each item, one point per day: the middle of the average prices of the cities, as the reference price is the middle of
    /// their offers, and the units sold in all of them. One city with a strange sale therefore does not move the day.
    /// </summary>
    public static async Task<IReadOnlyDictionary<string, IReadOnlyList<SourceDailyPoint>>> ParseTradesAsync(
        Stream body, string currencyCode, CancellationToken cancellationToken)
    {
        using JsonDocument document = await ReadArrayAsync(body, cancellationToken);
        Dictionary<string, SortedDictionary<DateOnly, List<(decimal Price, decimal Units)>>> items = new(StringComparer.Ordinal);
        foreach (JsonElement series in document.RootElement.EnumerateArray())
        {
            if (ReadText(series, "item_id") is not { } item || !series.TryGetProperty("data", out JsonElement data) || data.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            if (!items.TryGetValue(item, out SortedDictionary<DateOnly, List<(decimal Price, decimal Units)>>? days))
            {
                items.Add(item, days = []);
            }

            foreach (JsonElement point in data.EnumerateArray())
            {
                if (ReadTime(point, "timestamp") is { } time
                    && ReadNumber(point, "avg_price") is { } price and > 0m
                    && ReadNumber(point, "item_count") is { } units and > 0m)
                {
                    DateOnly day = DateOnly.FromDateTime(time);
                    if (!days.TryGetValue(day, out List<(decimal Price, decimal Units)>? cities))
                    {
                        days.Add(day, cities = []);
                    }

                    cities.Add((price, units));
                }
            }
        }

        return items.ToDictionary(
            item => item.Key,
            item => (IReadOnlyList<SourceDailyPoint>)[.. item.Value.Select(day => new SourceDailyPoint(
                day.Key,
                "AverageSale",
                Median([.. day.Value.Select(city => city.Price)]),
                currencyCode,
                (int)Math.Min(day.Value.Sum(city => city.Units), int.MaxValue)))],
            StringComparer.Ordinal);
    }

    private static decimal Median(decimal[] prices)
    {
        Array.Sort(prices);
        int middle = prices.Length / 2;
        return prices.Length % 2 == 1 ? prices[middle] : (prices[middle - 1] + prices[middle]) / 2m;
    }

    private static async Task<JsonDocument> ReadArrayAsync(Stream body, CancellationToken cancellationToken)
    {
        JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
        if (document.RootElement.ValueKind == JsonValueKind.Array)
        {
            return document;
        }

        document.Dispose();
        throw new HttpRequestException("The response of the Albion Online Data Project is not an array.");
    }

    private static string? ReadText(JsonElement row, string name) =>
        row.ValueKind == JsonValueKind.Object && row.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static decimal? ReadNumber(JsonElement row, string name) =>
        row.ValueKind == JsonValueKind.Object
        && row.TryGetProperty(name, out JsonElement value)
        && value.ValueKind == JsonValueKind.Number
        && value.TryGetDecimal(out decimal number)
            ? number
            : null;

    /// <summary>The times have no zone and are in Coordinated Universal Time. The year 1 stands for "never".</summary>
    private static DateTime? ReadTime(JsonElement row, string name) =>
        DateTime.TryParse(ReadText(row, name), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTime time)
        && time.Year > 1
            ? time
            : null;
}
