using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Ingestion.History.SteamListingHistory;

/// <summary>The daily series read from one listing page and the number of points that were skipped.</summary>
public sealed record SteamListingHistoryParseResult(IReadOnlyList<SourceDailyPoint> Points, string? CurrencyCode, int SkippedPointCount);

/// <summary>
/// Reads the <c>prices</c> array (objects with <c>time</c> in Unix seconds, <c>price_median</c> and <c>purchases</c>) and
/// the <c>eCurrency</c> value out of the serialised query state of a public listing page, and aggregates the hourly
/// points to one point per Coordinated Universal Time day. Pure: no network, no conversion. A page without a
/// <c>prices</c> array, or with an unknown currency, yields no points.
/// </summary>
public static partial class SteamListingHistoryPageParser
{
    public const string PriceKind = "MedianSale";

    public static SteamListingHistoryParseResult Parse(string pageText)
    {
        ArgumentNullException.ThrowIfNull(pageText);

        string text = pageText.Contains("&quot;prices&quot;", StringComparison.Ordinal) ? WebUtility.HtmlDecode(pageText) : pageText;

        string? currencyCode = null;
        Match currencyMatch = CurrencyPattern().Match(text);
        if (currencyMatch.Success
            && int.TryParse(currencyMatch.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int identifier)
            && SteamCurrencies.TryGetCode(identifier, out string code))
        {
            currencyCode = code;
        }

        string? arrayText = FindPricesArray(text);
        if (arrayText is null || currencyCode is null)
        {
            return new SteamListingHistoryParseResult([], currencyCode, 0);
        }

        List<SteamListingHistoryPoint> points = [];
        int skippedPointCount = 0;
        using JsonDocument document = JsonDocument.Parse(arrayText);
        foreach (JsonElement element in document.RootElement.EnumerateArray())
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

        return new SteamListingHistoryParseResult(Aggregate(points, currencyCode), currencyCode, skippedPointCount);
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

    /// <summary>Returns the text of the first <c>"prices": [ ... ]</c> array of the page, or null.</summary>
    private static string? FindPricesArray(string text)
    {
        int searchFrom = 0;
        while (true)
        {
            int keyIndex = text.IndexOf("\"prices\"", searchFrom, StringComparison.Ordinal);
            if (keyIndex < 0)
            {
                return null;
            }

            searchFrom = keyIndex + 1;
            int position = keyIndex + "\"prices\"".Length;
            while (position < text.Length && char.IsWhiteSpace(text[position]))
            {
                position++;
            }

            if (position >= text.Length || text[position] != ':')
            {
                continue;
            }

            position++;
            while (position < text.Length && char.IsWhiteSpace(text[position]))
            {
                position++;
            }

            if (position < text.Length && text[position] == '[')
            {
                return ReadBalancedArray(text, position);
            }
        }
    }

    private static string? ReadBalancedArray(string text, int start)
    {
        int depth = 0;
        bool inString = false;
        for (int index = start; index < text.Length; index++)
        {
            char current = text[index];
            if (inString)
            {
                if (current == '\\')
                {
                    index++;
                }
                else if (current == '"')
                {
                    inString = false;
                }

                continue;
            }

            switch (current)
            {
                case '"':
                    inString = true;
                    break;
                case '[':
                    depth++;
                    break;
                case ']':
                    depth--;
                    if (depth == 0)
                    {
                        return text[start..(index + 1)];
                    }

                    break;
            }
        }

        return null;
    }

    [GeneratedRegex("\"eCurrency\"\\s*:\\s*\"?(\\d+)", RegexOptions.CultureInvariant)]
    private static partial Regex CurrencyPattern();
}
