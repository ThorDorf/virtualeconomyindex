using System.Globalization;
using System.Text.Json;
using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Ingestion.Connectors.EveSwaggerInterface;

/// <summary>Reads the responses of the EVE Swagger Interface. Pure: a stream in, records out.</summary>
internal static class EveSwaggerInterfaceResponseParser
{
    public static async Task<IReadOnlyList<EveMarketOrder>> ParseOrdersAsync(Stream body, CancellationToken cancellationToken)
    {
        using JsonDocument document = await ReadArrayAsync(body, cancellationToken);
        List<EveMarketOrder> orders = [];
        foreach (JsonElement row in document.RootElement.EnumerateArray())
        {
            if (ReadNumber(row, "type_id") is { } type
                && ReadNumber(row, "location_id") is { } station
                && ReadNumber(row, "price") is { } price and > 0m
                && ReadNumber(row, "volume_remain") is { } unitsLeft and > 0m)
            {
                bool isBuyOrder = row.TryGetProperty("is_buy_order", out JsonElement buy) && buy.ValueKind == JsonValueKind.True;
                orders.Add(new EveMarketOrder((int)type, (long)station, isBuyOrder, price, (long)unitsLeft));
            }
        }

        return orders;
    }

    /// <summary>One point per day with trades: the average price and the units traded.</summary>
    public static async Task<IReadOnlyList<SourceDailyPoint>> ParseHistoryAsync(Stream body, string currencyCode, CancellationToken cancellationToken)
    {
        using JsonDocument document = await ReadArrayAsync(body, cancellationToken);
        SortedDictionary<DateOnly, SourceDailyPoint> points = [];
        foreach (JsonElement row in document.RootElement.EnumerateArray())
        {
            if (row.ValueKind == JsonValueKind.Object
                && row.TryGetProperty("date", out JsonElement date)
                && date.ValueKind == JsonValueKind.String
                && DateOnly.TryParseExact(date.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly day)
                && ReadNumber(row, "average") is { } average and > 0m)
            {
                int volume = (int)Math.Clamp(ReadNumber(row, "volume") ?? 0m, 0m, int.MaxValue);
                points[day] = new SourceDailyPoint(day, "AverageSale", average, currencyCode, volume);
            }
        }

        return [.. points.Values];
    }

    private static async Task<JsonDocument> ReadArrayAsync(Stream body, CancellationToken cancellationToken)
    {
        JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
        if (document.RootElement.ValueKind == JsonValueKind.Array)
        {
            return document;
        }

        document.Dispose();
        throw new HttpRequestException("The response of the EVE Swagger Interface is not an array.");
    }

    private static decimal? ReadNumber(JsonElement row, string name) =>
        row.ValueKind == JsonValueKind.Object
        && row.TryGetProperty(name, out JsonElement value)
        && value.ValueKind == JsonValueKind.Number
        && value.TryGetDecimal(out decimal number)
            ? number
            : null;
}
