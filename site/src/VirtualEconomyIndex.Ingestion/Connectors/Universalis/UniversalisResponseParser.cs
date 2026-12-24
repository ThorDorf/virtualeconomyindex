using System.Text.Json;
using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Ingestion.Connectors.Universalis;

/// <summary>
/// Reads the responses of Universalis. Pure: a stream in, records out. The names of buyers and sellers in a response are never
/// read (data sources section 1.2, rule 5).
/// </summary>
internal static class UniversalisResponseParser
{
    private static readonly (string Name, bool IsHighQuality)[] Qualities = [("nq", false), ("hq", true)];

    public static async Task<IReadOnlyList<int>> ParseMarketableItemsAsync(Stream body, CancellationToken cancellationToken)
    {
        using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
        {
            throw new HttpRequestException("The Universalis list of marketable items is not an array.");
        }

        return [.. document.RootElement.EnumerateArray().Where(element => element.ValueKind == JsonValueKind.Number).Select(element => element.GetInt32())];
    }

    /// <summary>One price per item and quality that is for sale in the data centre.</summary>
    public static async Task<IReadOnlyList<UniversalisPrice>> ParsePricesAsync(Stream body, CancellationToken cancellationToken)
    {
        using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
        if (document.RootElement.ValueKind != JsonValueKind.Object || Child(document.RootElement, "results") is not { ValueKind: JsonValueKind.Array } results)
        {
            throw new HttpRequestException("The Universalis price response has no results array.");
        }

        List<UniversalisPrice> prices = [];
        foreach (JsonElement result in results.EnumerateArray())
        {
            if (ReadNumber(result, "itemId") is not { } itemIdentifier)
            {
                continue;
            }

            Dictionary<decimal, DateTime> uploads = ReadUploadTimes(result);
            foreach ((string name, bool isHighQuality) in Qualities)
            {
                JsonElement? quality = Child(result, name);
                JsonElement? lowest = Child(Child(quality, "minListing"), "dc");
                decimal? price = ReadNumber(lowest, "price") is > 0m and var listed ? listed : null;

                // Every item has a normal quality. High quality exists when it is for sale or was sold.
                if (price is null && isHighQuality && Child(Child(quality, "recentPurchase"), "dc") is null)
                {
                    continue;
                }

                prices.Add(new UniversalisPrice(
                    new UniversalisItemKey((int)itemIdentifier, isHighQuality),
                    price,
                    ReadNumber(lowest, "worldId") is { } world && uploads.TryGetValue(world, out DateTime uploadedAtUtc) ? uploadedAtUtc : null,
                    ReadNumber(Child(Child(quality, "dailySaleVelocity"), "dc"), "quantity"),
                    ReadNumber(Child(Child(quality, "averageSalePrice"), "dc"), "price") ?? ReadNumber(Child(Child(quality, "recentPurchase"), "dc"), "price")));
            }
        }

        return prices;
    }

    /// <summary>The middle price per unit of the latest sales, for each item and quality with at least <paramref name="minimumSales"/> of them.</summary>
    public static async Task<IReadOnlyDictionary<UniversalisItemKey, decimal>> ParseLatestSalesAsync(Stream body, int minimumSales, CancellationToken cancellationToken)
    {
        using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
        Dictionary<UniversalisItemKey, decimal> medians = [];
        if (Child(document.RootElement, "items") is not { ValueKind: JsonValueKind.Object } items)
        {
            return medians;
        }

        foreach (JsonProperty item in items.EnumerateObject())
        {
            if (!UniversalisItemKey.TryParse(item.Name, out UniversalisItemKey key) || Child(item.Value, "recentHistory") is not { ValueKind: JsonValueKind.Array } sales)
            {
                continue;
            }

            foreach (IGrouping<bool, decimal> quality in sales.EnumerateArray()
                .Where(sale => ReadNumber(sale, "pricePerUnit") > 0m)
                .GroupBy(sale => Child(sale, "hq") is { ValueKind: JsonValueKind.True }, sale => ReadNumber(sale, "pricePerUnit")!.Value)
                .Where(quality => quality.Count() >= minimumSales))
            {
                medians[new UniversalisItemKey(key.ItemIdentifier, quality.Key)] = Median([.. quality]);
            }
        }

        return medians;
    }

    /// <summary>
    /// The sales of every finished day by item and quality: the median price per unit, which one absurd sale does not move, and the
    /// units sold. A response for one item has no list around it.
    /// </summary>
    public static async Task<IReadOnlyDictionary<UniversalisItemKey, IReadOnlyList<SourceDailyPoint>>> ParseDailySalesAsync(
        Stream body, string currencyCode, DateOnly today, CancellationToken cancellationToken)
    {
        using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
        JsonElement root = document.RootElement;
        IEnumerable<JsonElement> items = Child(root, "items") is { ValueKind: JsonValueKind.Object } list
            ? list.EnumerateObject().Select(property => property.Value)
            : Child(root, "entries") is not null
                ? [root]
                : throw new HttpRequestException("The Universalis sales response has neither items nor entries.");

        Dictionary<UniversalisItemKey, Dictionary<DateOnly, List<(decimal Price, decimal Quantity)>>> sales = [];
        foreach (JsonElement item in items)
        {
            if (ReadNumber(item, "itemID") is not { } itemIdentifier || Child(item, "entries") is not { ValueKind: JsonValueKind.Array } entries)
            {
                continue;
            }

            foreach (JsonElement entry in entries.EnumerateArray())
            {
                if (ReadTime(entry, "timestamp") is not { } soldAtUtc
                    || ReadNumber(entry, "pricePerUnit") is not ({ } price and > 0m)
                    || ReadNumber(entry, "quantity") is not ({ } quantity and > 0m)
                    || DateOnly.FromDateTime(soldAtUtc) is var day && day >= today)
                {
                    continue;
                }

                UniversalisItemKey key = new((int)itemIdentifier, Child(entry, "hq") is { ValueKind: JsonValueKind.True });
                if (!sales.TryGetValue(key, out Dictionary<DateOnly, List<(decimal Price, decimal Quantity)>>? days))
                {
                    sales.Add(key, days = []);
                }

                if (!days.TryGetValue(day, out List<(decimal Price, decimal Quantity)>? ofDay))
                {
                    days.Add(day, ofDay = []);
                }

                ofDay.Add((price, quantity));
            }
        }

        return sales.ToDictionary(
            entry => entry.Key,
            entry => (IReadOnlyList<SourceDailyPoint>)[.. entry.Value
                .OrderBy(day => day.Key)
                .Select(day => new SourceDailyPoint(
                    day.Key,
                    "MedianSale",
                    Median([.. day.Value.Select(sale => sale.Price)]),
                    currencyCode,
                    (int)Math.Min(day.Value.Sum(sale => sale.Quantity), int.MaxValue)))]);
    }

    private static decimal Median(List<decimal> prices)
    {
        prices.Sort();
        int middle = prices.Count / 2;
        return prices.Count % 2 == 1 ? prices[middle] : (prices[middle - 1] + prices[middle]) / 2m;
    }

    private static Dictionary<decimal, DateTime> ReadUploadTimes(JsonElement result)
    {
        Dictionary<decimal, DateTime> uploads = [];
        if (Child(result, "worldUploadTimes") is { ValueKind: JsonValueKind.Array } times)
        {
            foreach (JsonElement time in times.EnumerateArray())
            {
                if (ReadNumber(time, "worldId") is { } world && ReadTime(time, "timestamp") is { } uploadedAtUtc)
                {
                    uploads[world] = uploadedAtUtc;
                }
            }
        }

        return uploads;
    }

    private static JsonElement? Child(JsonElement? parent, string name) =>
        parent is { ValueKind: JsonValueKind.Object } element && element.TryGetProperty(name, out JsonElement value) && value.ValueKind != JsonValueKind.Null
            ? value
            : null;

    private static decimal? ReadNumber(JsonElement? parent, string name) =>
        Child(parent, name) is { ValueKind: JsonValueKind.Number } value && value.TryGetDecimal(out decimal number) ? number : null;

    /// <summary>The source gives some times in seconds and some in milliseconds; seconds pass this limit in the year 5138.</summary>
    private static DateTime? ReadTime(JsonElement parent, string name)
    {
        const decimal FirstMilliseconds = 100_000_000_000m;
        return ReadNumber(parent, name) switch
        {
            > 0m and < FirstMilliseconds and { } seconds => DateTimeOffset.FromUnixTimeSeconds((long)seconds).UtcDateTime,
            >= FirstMilliseconds and < 253402300800000m and { } milliseconds => DateTimeOffset.FromUnixTimeMilliseconds((long)milliseconds).UtcDateTime,
            _ => null,
        };
    }
}
