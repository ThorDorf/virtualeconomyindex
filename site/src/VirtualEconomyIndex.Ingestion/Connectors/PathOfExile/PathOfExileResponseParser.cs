using System.Text.Json;

namespace VirtualEconomyIndex.Ingestion.Connectors.PathOfExile;

/// <summary>Reads the hourly trades of the currency exchange. Pure: a stream in, a record out.</summary>
internal static class PathOfExileResponseParser
{
    private const string IdentifierPrefix = "Metadata/Items/";

    /// <summary>
    /// The trades of one league in the requested hour; null while the source has not published that hour. An item without a trade
    /// for one of the two reference currencies has no price and is left out.
    /// </summary>
    public static async Task<PathOfExileHour?> ParseAsync(Stream body, DateTime startsAtUtc, PathOfExileOptions options, CancellationToken cancellationToken)
    {
        using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
        JsonElement root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("markets", out JsonElement markets)
            || markets.ValueKind != JsonValueKind.Array
            || !root.TryGetProperty("next_change_id", out JsonElement next)
            || next.ValueKind != JsonValueKind.Number
            || !next.TryGetInt64(out long nextHour))
        {
            throw new HttpRequestException("The Path of Exile currency exchange response has no markets or no next hour.");
        }

        // At the end of the published hours the source names the requested hour again.
        if (nextHour <= new DateTimeOffset(startsAtUtc).ToUnixTimeSeconds())
        {
            return null;
        }

        List<Market> trades = [.. markets.EnumerateArray().Select(row => ReadMarket(row, options.League)).OfType<Market>()];
        decimal? secondPrice = null;
        foreach (Market market in trades)
        {
            if (market.TryGetPrice(options.SecondReferenceItem, options.ReferenceItem, out decimal price))
            {
                secondPrice = price;
            }
        }

        Dictionary<string, (decimal Value, decimal PricedVolume, decimal Volume)> totals = new(StringComparer.Ordinal);
        foreach (Market market in trades)
        {
            Add(market.First, market.FirstVolume, market.Second, market.SecondVolume);
            Add(market.Second, market.SecondVolume, market.First, market.FirstVolume);
        }

        return new PathOfExileHour(startsAtUtc, totals
            .Where(entry => entry.Value.PricedVolume > 0m)
            .ToDictionary(
                entry => entry.Key,
                entry => new PathOfExileTrades(entry.Value.Value / entry.Value.PricedVolume, (long)entry.Value.Volume),
                StringComparer.Ordinal));

        void Add(string item, decimal volume, string paidWith, decimal paid)
        {
            if (item == options.ReferenceItem)
            {
                return;
            }

            // The second currency gets its price from the reference currency alone, never from itself.
            decimal? unitValue = paidWith == options.ReferenceItem ? 1m : paidWith == options.SecondReferenceItem ? secondPrice : null;
            (decimal value, decimal pricedVolume, decimal total) = totals.GetValueOrDefault(item);
            totals[item] = unitValue is { } unit
                ? (value + (paid * unit), pricedVolume + volume, total + volume)
                : (value, pricedVolume, total + volume);
        }
    }

    /// <summary>One market with trades in the league; null for any other row and for a row that cannot be read.</summary>
    private static Market? ReadMarket(JsonElement row, string league)
    {
        if (row.ValueKind != JsonValueKind.Object
            || !row.TryGetProperty("league", out JsonElement leagueName)
            || leagueName.ValueKind != JsonValueKind.String
            || !leagueName.ValueEquals(league)
            || !row.TryGetProperty("market_pair", out JsonElement pair)
            || pair.ValueKind != JsonValueKind.Array
            || pair.GetArrayLength() != 2
            || pair[0].ValueKind != JsonValueKind.String
            || pair[1].ValueKind != JsonValueKind.String
            || !row.TryGetProperty("volume_traded", out JsonElement volumes)
            || volumes.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        string first = pair[0].GetString()!;
        string second = pair[1].GetString()!;
        return ReadVolume(volumes, first) is { } firstVolume and > 0m && ReadVolume(volumes, second) is { } secondVolume and > 0m
            ? new Market(ToIdentifier(first), firstVolume, ToIdentifier(second), secondVolume)
            : null;
    }

    private static decimal? ReadVolume(JsonElement volumes, string item) =>
        volumes.TryGetProperty(item, out JsonElement volume) && volume.ValueKind == JsonValueKind.Number && volume.TryGetInt64(out long number) ? number : null;

    private static string ToIdentifier(string source) =>
        source.StartsWith(IdentifierPrefix, StringComparison.Ordinal) ? source[IdentifierPrefix.Length..] : source;

    private sealed record Market(string First, decimal FirstVolume, string Second, decimal SecondVolume)
    {
        public bool TryGetPrice(string item, string paidWith, out decimal price)
        {
            price = First == item && Second == paidWith ? SecondVolume / FirstVolume
                : Second == item && First == paidWith ? FirstVolume / SecondVolume
                : 0m;
            return price > 0m;
        }
    }
}
