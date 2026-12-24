using System.Globalization;
using System.Text.Json;
using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Ingestion.Connectors.RuneScapeWiki;

/// <summary>
/// Reads the responses of the RuneScape wiki. Pure: a stream in, records out. Prices pass the range of a 32-bit integer
/// (the dearest items cost billions of coins), so they are read as decimals.
/// </summary>
internal static class RuneScapeWikiResponseParser
{
    /// <summary>The newest prices by item identifier; a side without a trade is null.</summary>
    public static async Task<IReadOnlyDictionary<int, RuneScapeWikiLatestPrice>> ParseLatestAsync(Stream body, CancellationToken cancellationToken)
    {
        using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
        Dictionary<int, RuneScapeWikiLatestPrice> prices = [];
        foreach ((int identifier, JsonElement row) in ReadItemRows(document.RootElement))
        {
            prices[identifier] = new RuneScapeWikiLatestPrice(
                ReadPrice(row, "high"),
                ReadTime(row, "highTime"),
                ReadPrice(row, "low"),
                ReadTime(row, "lowTime"));
        }

        return prices;
    }

    /// <summary>The traded volume by item identifier: instant buys and instant sells together.</summary>
    public static async Task<IReadOnlyDictionary<int, int>> ParseVolumesAsync(Stream body, CancellationToken cancellationToken)
    {
        using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
        Dictionary<int, int> volumes = [];
        foreach ((int identifier, JsonElement row) in ReadItemRows(document.RootElement))
        {
            volumes[identifier] = ReadVolume(row);
        }

        return volumes;
    }

    /// <summary>The same response as <see cref="ParseVolumesAsync"/>, with the day it is about and the average prices of that day.</summary>
    public static async Task<RuneScapeWikiDailyTrades> ParseDailyTradesAsync(Stream body, CancellationToken cancellationToken)
    {
        using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
        List<RuneScapeWikiDailyTrade> trades = [];
        foreach ((int identifier, JsonElement row) in ReadItemRows(document.RootElement))
        {
            if (ReadAveragePrice(row) is { } price && ReadVolume(row) is var volume and > 0)
            {
                trades.Add(new RuneScapeWikiDailyTrade(identifier, price, volume));
            }
        }

        DateTime day = ReadTime(document.RootElement, "timestamp") ?? throw new HttpRequestException("The RuneScape wiki trades do not say which day they are about.");
        return new RuneScapeWikiDailyTrades(DateOnly.FromDateTime(day), trades);
    }

    /// <summary>The trades of five minutes. The price of an item is the average of all its trades, those of buyers and of sellers.</summary>
    public static async Task<RuneScapeWikiRecentTrades> ParseRecentTradesAsync(Stream body, CancellationToken cancellationToken)
    {
        using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
        List<RuneScapeWikiRecentTrade> trades = [];
        foreach ((int identifier, JsonElement row) in ReadItemRows(document.RootElement))
        {
            decimal bought = ReadPrice(row, "avgHighPrice") is null ? 0m : ReadNumber(row, "highPriceVolume") ?? 0m;
            decimal sold = ReadPrice(row, "avgLowPrice") is null ? 0m : ReadNumber(row, "lowPriceVolume") ?? 0m;
            decimal value = (bought * (ReadPrice(row, "avgHighPrice") ?? 0m)) + (sold * (ReadPrice(row, "avgLowPrice") ?? 0m));
            if (bought >= 0m && sold >= 0m && bought + sold > 0m)
            {
                trades.Add(new RuneScapeWikiRecentTrade(identifier, value / (bought + sold), bought + sold));
            }
        }

        DateTime start = ReadTime(document.RootElement, "timestamp") ?? throw new HttpRequestException("The RuneScape wiki trades do not say which minutes they are about.");
        return new RuneScapeWikiRecentTrades(start, trades);
    }

    /// <summary>The average prices of one hour. A side without a trade is null.</summary>
    public static async Task<IReadOnlyDictionary<int, RuneScapeWikiHourPrices>> ParseHourPricesAsync(Stream body, DateTime hourStartUtc, CancellationToken cancellationToken)
    {
        using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
        if (ReadTime(document.RootElement, "timestamp") is { } start && start != hourStartUtc)
        {
            throw new HttpRequestException("The RuneScape wiki answered with the prices of another hour.");
        }

        Dictionary<int, RuneScapeWikiHourPrices> prices = [];
        foreach ((int identifier, JsonElement row) in ReadItemRows(document.RootElement))
        {
            prices[identifier] = new RuneScapeWikiHourPrices(
                ReadPrice(row, "avgHighPrice"),
                ReadNumber(row, "highPriceVolume") ?? 0m,
                ReadPrice(row, "avgLowPrice"),
                ReadNumber(row, "lowPriceVolume") ?? 0m);
        }

        return prices;
    }

    /// <summary>The item list; a row without an identifier or a name is left out.</summary>
    public static async Task<IReadOnlyList<RuneScapeWikiItem>> ParseItemsAsync(Stream body, CancellationToken cancellationToken)
    {
        using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
        {
            throw new HttpRequestException("The RuneScape wiki item list is not an array.");
        }

        List<RuneScapeWikiItem> items = [];
        foreach (JsonElement row in document.RootElement.EnumerateArray())
        {
            if (row.ValueKind != JsonValueKind.Object
                || ReadInteger(row, "id") is not { } identifier
                || !row.TryGetProperty("name", out JsonElement name)
                || name.ValueKind != JsonValueKind.String
                || string.IsNullOrWhiteSpace(name.GetString()))
            {
                continue;
            }

            items.Add(new RuneScapeWikiItem(
                identifier,
                name.GetString()!.Trim(),
                row.TryGetProperty("members", out JsonElement members) && members.ValueKind == JsonValueKind.True,
                ReadInteger(row, "limit"),
                ReadInteger(row, "lowalch"),
                ReadInteger(row, "highalch"),
                ReadInteger(row, "value")));
        }

        return items;
    }

    /// <summary>One point per day: the average instant-buy price, the side the current price shows, or else the instant-sell price.</summary>
    public static async Task<IReadOnlyList<SourceDailyPoint>> ParseDailySeriesAsync(Stream body, string currencyCode, CancellationToken cancellationToken)
    {
        using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
        if (document.RootElement.ValueKind != JsonValueKind.Object
            || !document.RootElement.TryGetProperty("data", out JsonElement data)
            || data.ValueKind != JsonValueKind.Array)
        {
            throw new HttpRequestException("The RuneScape wiki series has no data array.");
        }

        // Version 2 chooses the step itself and says that it may change; anything but days would be stored as wrong daily averages.
        if (ReadNumber(document.RootElement, "timestep") is { } step && step != 86400m)
        {
            throw new HttpRequestException("The RuneScape wiki series is not daily.");
        }

        SortedDictionary<DateOnly, SourceDailyPoint> points = [];
        foreach (JsonElement row in data.EnumerateArray().Where(row => row.ValueKind == JsonValueKind.Object))
        {
            if (ReadTime(row, "timestamp") is { } time && ReadAveragePrice(row) is { } price)
            {
                DateOnly date = DateOnly.FromDateTime(time);
                points[date] = new SourceDailyPoint(date, "AverageSale", price, currencyCode, ReadVolume(row));
            }
        }

        return [.. points.Values];
    }

    /// <summary><c>{"561":[{"id":"561","price":345,"volume":7821891,"timestamp":1797975882000}]}</c>, the time in milliseconds.</summary>
    public static async Task<IReadOnlyList<SourceDailyPoint>> ParseGuideSeriesAsync(Stream body, string itemIdentifier, string currencyCode, CancellationToken cancellationToken)
    {
        using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
        if (document.RootElement.ValueKind != JsonValueKind.Object
            || !document.RootElement.TryGetProperty(itemIdentifier, out JsonElement data)
            || data.ValueKind != JsonValueKind.Array)
        {
            throw new HttpRequestException("The guide price series does not hold the item.");
        }

        SortedDictionary<DateOnly, SourceDailyPoint> points = [];
        foreach (JsonElement row in data.EnumerateArray().Where(row => row.ValueKind == JsonValueKind.Object))
        {
            if (ReadNumber(row, "timestamp") is { } milliseconds and > 0m and < 253402300800000m && ReadPrice(row, "price") is { } price)
            {
                DateOnly date = DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeMilliseconds((long)milliseconds).UtcDateTime);
                points[date] = new SourceDailyPoint(date, "GuidePrice", price, currencyCode, (int)Math.Clamp(ReadNumber(row, "volume") ?? 0m, 0m, int.MaxValue));
            }
        }

        return [.. points.Values];
    }

    /// <summary><c>{"4151":{"id":"4151","timestamp":"2026-12-23T17:31:29.000Z","price":716810,"volume":749}}</c></summary>
    public static async Task<IReadOnlyDictionary<int, decimal>> ParseLatestGuidePricesAsync(Stream body, CancellationToken cancellationToken)
    {
        using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
        Dictionary<int, decimal> prices = [];
        if (document.RootElement.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty property in document.RootElement.EnumerateObject())
            {
                if (property.Value.ValueKind == JsonValueKind.Object
                    && int.TryParse(property.Name, NumberStyles.None, CultureInfo.InvariantCulture, out int identifier)
                    && ReadPrice(property.Value, "price") is { } price)
                {
                    prices[identifier] = price;
                }
            }
        }

        return prices;
    }

    private static IEnumerable<(int Identifier, JsonElement Row)> ReadItemRows(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("data", out JsonElement data) || data.ValueKind != JsonValueKind.Object)
        {
            throw new HttpRequestException("The RuneScape wiki response has no data object.");
        }

        foreach (JsonProperty property in data.EnumerateObject())
        {
            if (property.Value.ValueKind == JsonValueKind.Object
                && int.TryParse(property.Name, NumberStyles.None, CultureInfo.InvariantCulture, out int identifier))
            {
                yield return (identifier, property.Value);
            }
        }
    }

    private static int ReadVolume(JsonElement row)
    {
        decimal volume = (ReadNumber(row, "highPriceVolume") ?? 0m) + (ReadNumber(row, "lowPriceVolume") ?? 0m);
        return (int)Math.Clamp(volume, 0m, int.MaxValue);
    }

    private static decimal? ReadPrice(JsonElement row, string name) => ReadNumber(row, name) is { } price and > 0m ? price : null;

    private static decimal? ReadAveragePrice(JsonElement row) => ReadPrice(row, "avgHighPrice") ?? ReadPrice(row, "avgLowPrice");

    private static int? ReadInteger(JsonElement row, string name) =>
        row.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number) ? number : null;

    private static decimal? ReadNumber(JsonElement row, string name) =>
        row.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out decimal number) ? number : null;

    private static DateTime? ReadTime(JsonElement row, string name) =>
        ReadNumber(row, name) is { } seconds and > 0m and < 253402300800m ? DateTimeOffset.FromUnixTimeSeconds((long)seconds).UtcDateTime : null;
}

/// <summary>The last instant buy (<paramref name="High"/>) and the last instant sell (<paramref name="Low"/>) of an item, with their times.</summary>
internal sealed record RuneScapeWikiLatestPrice(decimal? High, DateTime? HighTimeUtc, decimal? Low, DateTime? LowTimeUtc);
