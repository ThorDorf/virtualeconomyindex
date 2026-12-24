using System.Buffers;
using System.Globalization;
using System.Text.Json;
using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Ingestion.History.SteamListingHistory;

/// <summary>The daily series and the outfits read from one listing page, by market hash name, and the number of points that were skipped.</summary>
public sealed record SteamListingHistoryParseResult(
    IReadOnlyDictionary<string, IReadOnlyList<SourceDailyPoint>> SeriesByName,
    IReadOnlyDictionary<string, SourceItemOutfit> OutfitsByName,
    int SkippedPointCount);

/// <summary>
/// Reads the price histories out of a public listing page. The page carries its data as a JSON text inside a JSON string,
/// <c>"queryData":"{\"queries\":[...]}"</c>. A query with the key <c>["market", "pricehistory", application, name]</c> holds the history
/// of one market hash name, the one with <c>description</c> in its place describes the item, and the page of one weapon finish holds one for every exterior, StatTrak and Souvenir version. Hourly
/// points are aggregated to one point per Coordinated Universal Time day. Pure: no network, no conversion.
/// </summary>
public static class SteamListingHistoryPageParser
{
    public const string PriceKind = "MedianSale";

    private const string PriceHistoryQueryName = "pricehistory";
    private const string DescriptionQueryName = "description";

    /// <exception cref="InvalidDataException">The page has no query data: Steam has changed the page, or answered with another one.</exception>
    /// <exception cref="JsonException">The query data is not JSON.</exception>
    public static SteamListingHistoryParseResult Parse(ReadOnlySpan<byte> page)
    {
        ReadOnlySpan<byte> marker = "\"queryData\":"u8;
        int markerIndex = page.IndexOf(marker);
        if (markerIndex < 0)
        {
            throw new InvalidDataException("The Steam listing page has no query data.");
        }

        Utf8JsonReader literal = new(page[(markerIndex + marker.Length)..]);
        if (!literal.Read() || literal.TokenType != JsonTokenType.String)
        {
            throw new InvalidDataException("The query data of the Steam listing page is not a text.");
        }

        // The page is several megabytes, so the text is unescaped into a rented buffer and never becomes a string.
        byte[] buffer = ArrayPool<byte>.Shared.Rent(literal.ValueSpan.Length);
        try
        {
            int length = literal.CopyString(buffer);
            using JsonDocument document = JsonDocument.Parse(buffer.AsMemory(0, length));
            return ReadQueries(document.RootElement);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private static SteamListingHistoryParseResult ReadQueries(JsonElement queryData)
    {
        Dictionary<string, IReadOnlyList<SourceDailyPoint>> seriesByName = new(StringComparer.Ordinal);
        Dictionary<string, SourceItemOutfit> outfitsByName = new(StringComparer.Ordinal);
        int skippedPointCount = 0;
        if (queryData.ValueKind != JsonValueKind.Object
            || !queryData.TryGetProperty("queries", out JsonElement queries)
            || queries.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException("The query data of the Steam listing page has no queries.");
        }

        foreach (JsonElement query in queries.EnumerateArray())
        {
            if (ReadName(query, DescriptionQueryName) is { } describedName)
            {
                if (SteamItemDescriptionReader.ReadOutfit(query, describedName) is { } outfit)
                {
                    outfitsByName[describedName] = outfit;
                }

                continue;
            }

            if (ReadName(query, PriceHistoryQueryName) is not { } name
                || !query.TryGetProperty("state", out JsonElement state)
                || state.ValueKind != JsonValueKind.Object
                || !state.TryGetProperty("data", out JsonElement data)
                || data.ValueKind != JsonValueKind.Object
                || !data.TryGetProperty("prices", out JsonElement prices)
                || prices.ValueKind != JsonValueKind.Array
                || !data.TryGetProperty("ecurrency", out JsonElement currency)
                || !currency.TryGetInt32(out int currencyIdentifier)
                || !SteamCurrencies.TryGetCode(currencyIdentifier, out string currencyCode))
            {
                continue;
            }

            List<SteamListingHistoryPoint> points = new(prices.GetArrayLength());
            foreach (JsonElement element in prices.EnumerateArray())
            {
                if (TryReadPoint(element, out SteamListingHistoryPoint? point))
                {
                    points.Add(point);
                }
                else
                {
                    skippedPointCount++;
                }
            }

            seriesByName[name] = Aggregate(points, currencyCode);
        }

        return new SteamListingHistoryParseResult(seriesByName, outfitsByName, skippedPointCount);
    }

    /// <summary>The market hash name of a query of this name; null for every other query.</summary>
    private static string? ReadName(JsonElement query, string queryName)
    {
        if (query.ValueKind != JsonValueKind.Object
            || !query.TryGetProperty("queryKey", out JsonElement key)
            || key.ValueKind != JsonValueKind.Array
            || key.GetArrayLength() != 4
            || key[1].ValueKind != JsonValueKind.String
            || !key[1].ValueEquals(queryName)
            || key[3].ValueKind != JsonValueKind.String)
        {
            return null;
        }

        return key[3].GetString();
    }

    /// <summary>
    /// One point per day. The price of a day is the volume-weighted median of its points' <c>price_median</c> (the lowest
    /// price at which the cumulative purchases reach half of the day's purchases; plain median when the day has no
    /// purchases), the volume is the sum of purchases.
    /// </summary>
    public static IReadOnlyList<SourceDailyPoint> Aggregate(IEnumerable<SteamListingHistoryPoint> points, string currencyCode)
    {
        return
        [
            .. points
                .GroupBy(point => DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(point.UnixSeconds).UtcDateTime))
                .OrderBy(group => group.Key)
                .Select(group => new SourceDailyPoint(
                    group.Key,
                    PriceKind,
                    WeightedMedian([.. group]),
                    currencyCode,
                    (int)Math.Min(int.MaxValue, group.Sum(point => (long)point.Purchases)))),
        ];
    }

    private static decimal WeightedMedian(IReadOnlyList<SteamListingHistoryPoint> dayPoints)
    {
        long totalPurchases = dayPoints.Sum(point => (long)point.Purchases);
        bool unweighted = totalPurchases <= 0;
        SteamListingHistoryPoint[] ordered = [.. dayPoints.OrderBy(point => point.PriceMedian)];
        long total = unweighted ? ordered.Length : totalPurchases;
        long cumulative = 0;
        foreach (SteamListingHistoryPoint point in ordered)
        {
            cumulative += unweighted ? 1 : point.Purchases;
            if (cumulative * 2 >= total)
            {
                return point.PriceMedian;
            }
        }

        return ordered[^1].PriceMedian;
    }

    private static bool TryReadPoint(JsonElement element, out SteamListingHistoryPoint point)
    {
        point = null!;
        if (element.ValueKind != JsonValueKind.Object
            || !element.TryGetProperty("time", out JsonElement time)
            || !element.TryGetProperty("price_median", out JsonElement price)
            || !TryGetDecimal(price, out decimal priceMedian)
            || priceMedian < 0
            || !TryGetDecimal(time, out decimal seconds)
            || seconds < 0
            || seconds > 253402300799m)
        {
            return false;
        }

        int purchases = 0;
        if (element.TryGetProperty("purchases", out JsonElement purchaseElement))
        {
            if (!TryGetDecimal(purchaseElement, out decimal purchaseValue) || purchaseValue < 0 || purchaseValue > int.MaxValue)
            {
                return false;
            }

            purchases = (int)purchaseValue;
        }

        point = new SteamListingHistoryPoint((long)seconds, priceMedian, purchases);
        return true;
    }

    private static bool TryGetDecimal(JsonElement element, out decimal value)
    {
        value = 0;
        return element.ValueKind switch
        {
            JsonValueKind.Number => element.TryGetDecimal(out value),
            JsonValueKind.String => decimal.TryParse(element.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out value),
            _ => false,
        };
    }
}
