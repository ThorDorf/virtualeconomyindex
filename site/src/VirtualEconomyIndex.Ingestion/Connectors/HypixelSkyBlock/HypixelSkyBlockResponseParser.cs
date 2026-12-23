using System.Text.Json;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.HypixelSkyBlock;

/// <summary>Reads the answer of the Bazaar. Pure: a stream in, observations out.</summary>
internal static class HypixelSkyBlockResponseParser
{
    /// <summary>
    /// One observation per product with a sell offer that players bought often enough in the last seven days. Without that condition a single
    /// offer at an invented price would be the price of an item nobody buys.
    /// </summary>
    /// <exception cref="HttpRequestException">The answer is not a Bazaar answer, or older than <c>MaximumMinutesBehind</c>: old prices must not look observed now.</exception>
    public static async Task<IReadOnlyList<MarketplaceObservation>> ParseAsync(Stream body, HypixelSkyBlockOptions options, DateTime observedAtUtc, CancellationToken cancellationToken)
    {
        using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
        JsonElement root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("products", out JsonElement products)
            || products.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("lastUpdated", out JsonElement lastUpdated)
            || lastUpdated.ValueKind != JsonValueKind.Number
            || !lastUpdated.TryGetInt64(out long updatedAt))
        {
            throw new HttpRequestException("The Hypixel SkyBlock Bazaar response has no products or no time.");
        }

        if (DateTimeOffset.FromUnixTimeMilliseconds(updatedAt).UtcDateTime < observedAtUtc.AddMinutes(-options.MaximumMinutesBehind))
        {
            throw new HttpRequestException($"The Hypixel SkyBlock Bazaar response is more than {options.MaximumMinutesBehind} minutes old.");
        }

        List<MarketplaceObservation> observations = [];
        foreach (JsonProperty product in products.EnumerateObject())
        {
            // "buy_summary" is what a buyer sees: the offers of the sellers, cheapest first.
            if (FirstPrice(product.Value, "buy_summary") is not { } lowestOffer
                || !product.Value.TryGetProperty("quick_status", out JsonElement status)
                || ReadCount(status, "buyMovingWeek") is not { } purchases
                || purchases < options.MinimumWeeklyPurchases)
            {
                continue;
            }

            observations.Add(new MarketplaceObservation(

                // A colon separates levels in configuration, where the item list is, so LOG:2 is LOG-2 here.
                // The Bazaar has no names. Items are matched by identifier; this name only appears in logs.
                MarketHashName: $"Hypixel SkyBlock item {product.Name}",
                ExternalItemIdentifier: product.Name.Replace(':', '-'),
                LowestPrice: lowestOffer,
                CurrencyCode: options.CurrencyCode,
                Quantity: ReadCount(status, "buyVolume") is { } offered ? (int)Math.Min(offered, int.MaxValue) : null,
                MedianPrice: null,
                HighestBuyOrderPrice: FirstPrice(product.Value, "sell_summary"),

                // The source has seven days in one number, not one day.
                SalesCountLast24Hours: null,
                ListingUrl: null,
                ObservedAtUtc: observedAtUtc,
                NextResumeCursor: null));
        }

        // The connector reports a complete snapshot, so an empty one would take every item off the market.
        return observations.Count > 0 ? observations : throw new HttpRequestException("The Hypixel SkyBlock Bazaar response has no product with a price.");
    }

    private static decimal? FirstPrice(JsonElement product, string summary) =>
        product.ValueKind == JsonValueKind.Object
        && product.TryGetProperty(summary, out JsonElement orders)
        && orders.ValueKind == JsonValueKind.Array
        && orders.GetArrayLength() > 0
        && orders[0].ValueKind == JsonValueKind.Object
        && orders[0].TryGetProperty("pricePerUnit", out JsonElement price)
        && price.ValueKind == JsonValueKind.Number
        && price.TryGetDecimal(out decimal value)
        && value > 0m
            ? value
            : null;

    private static long? ReadCount(JsonElement status, string name) =>
        status.ValueKind == JsonValueKind.Object && status.TryGetProperty(name, out JsonElement count) && count.ValueKind == JsonValueKind.Number && count.TryGetInt64(out long value) ? value : null;
}
