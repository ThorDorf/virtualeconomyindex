using System.Globalization;
using System.Text.Json;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.Waxpeer;

/// <summary>
/// Reads the Waxpeer price list (<c>{ "success": true, "items": [ ... ] }</c>) into normalised observations.
/// Pure: a stream in, observations and a skipped-row count out. No database, no network, no currency conversion.
/// </summary>
internal static class WaxpeerResponseParser
{
    public const string CurrencyCode = "USD";

    public static async Task<WaxpeerParseResult> ParseAsync(Stream responseStream, decimal priceDivisor, DateTime observedAtUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(responseStream);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(priceDivisor, 0m);

        using JsonDocument document = await JsonDocument.ParseAsync(responseStream, cancellationToken: cancellationToken);
        JsonElement root = document.RootElement;

        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("success", out JsonElement success)
            || success.ValueKind != JsonValueKind.True)
        {
            throw new HttpRequestException("The Waxpeer price list reported success as false or did not report it.");
        }

        int skippedRowCount = 0;
        Dictionary<string, MergedItem> itemsByName = new(StringComparer.Ordinal);
        List<string> namesInOrder = [];

        if (root.TryGetProperty("items", out JsonElement items) && items.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement element in items.EnumerateArray())
            {
                if (!TryReadRow(element, out WaxpeerPriceRow? row))
                {
                    skippedRowCount++;
                    continue;
                }

                // A name with no listed items has no price, whatever number the list carries for it.
                decimal? lowestPrice = row!.Count is > 0 ? row.MinimumPrice / priceDivisor : null;

                MarketplaceObservation observation = new(
                    MarketHashName: row.MarketHashName,
                    ExternalItemIdentifier: null,
                    LowestPrice: lowestPrice,
                    CurrencyCode: CurrencyCode,
                    Quantity: row.Count,
                    MedianPrice: null,
                    HighestBuyOrderPrice: null,
                    SalesCountLast24Hours: null,
                    ListingUrl: null,
                    ObservedAtUtc: observedAtUtc,
                    NextResumeCursor: null);

                if (!MarketplaceObservationValidator.IsValid(observation, out _))
                {
                    skippedRowCount++;
                    continue;
                }

                if (!itemsByName.TryGetValue(row.MarketHashName, out MergedItem? merged))
                {
                    merged = new MergedItem();
                    itemsByName.Add(row.MarketHashName, merged);
                    namesInOrder.Add(row.MarketHashName);
                }

                merged.Add(observation);
            }
        }

        List<MarketplaceObservation> observations = [];
        foreach (string name in namesInOrder)
        {
            observations.Add(itemsByName[name].ToObservation(name, observedAtUtc));
        }

        return new WaxpeerParseResult(observations, skippedRowCount);
    }

    /// <summary>
    /// Reads one element. A row without a usable <c>name</c>, or with a <c>min</c> or <c>count</c> that is neither a
    /// number nor a numeric string, is malformed. A null or absent value stays null. <c>steam_price</c> is never read.
    /// </summary>
    internal static bool TryReadRow(JsonElement element, out WaxpeerPriceRow? row)
    {
        row = null;
        if (element.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        if (!element.TryGetProperty("name", out JsonElement nameElement)
            || nameElement.ValueKind != JsonValueKind.String
            || string.IsNullOrEmpty(nameElement.GetString()))
        {
            return false;
        }

        if (!TryReadDecimal(element, "min", out decimal? minimum)
            || !TryReadInteger(element, "count", out int? count))
        {
            return false;
        }

        row = new WaxpeerPriceRow(nameElement.GetString()!, minimum, count);
        return true;
    }

    private static bool TryReadDecimal(JsonElement element, string propertyName, out decimal? value)
    {
        value = null;
        if (!element.TryGetProperty(propertyName, out JsonElement property) || property.ValueKind == JsonValueKind.Null)
        {
            return true;
        }

        switch (property.ValueKind)
        {
            case JsonValueKind.Number when property.TryGetDecimal(out decimal number):
                value = number;
                return true;
            case JsonValueKind.String
                when decimal.TryParse(property.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal parsed):
                value = parsed;
                return true;
            default:
                return false;
        }
    }

    private static bool TryReadInteger(JsonElement element, string propertyName, out int? value)
    {
        value = null;
        if (!element.TryGetProperty(propertyName, out JsonElement property) || property.ValueKind == JsonValueKind.Null)
        {
            return true;
        }

        switch (property.ValueKind)
        {
            case JsonValueKind.Number when property.TryGetInt32(out int number):
                value = number;
                return true;
            case JsonValueKind.String
                when int.TryParse(property.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed):
                value = parsed;
                return true;
            default:
                return false;
        }
    }

    /// <summary>Several rows for one name become one observation: the lowest non-null price and the summed quantities (connector procedure C6).</summary>
    private sealed class MergedItem
    {
        private decimal? lowestPrice;
        private int? quantitySum;

        public void Add(MarketplaceObservation observation)
        {
            if (observation.Quantity is int quantity)
            {
                quantitySum = (quantitySum ?? 0) + quantity;
            }

            if (observation.LowestPrice is decimal price && (lowestPrice is null || price < lowestPrice))
            {
                lowestPrice = price;
            }
        }

        public MarketplaceObservation ToObservation(string marketHashName, DateTime observedAtUtc) => new(
            MarketHashName: marketHashName,
            ExternalItemIdentifier: null,
            LowestPrice: lowestPrice,
            CurrencyCode: CurrencyCode,
            Quantity: quantitySum,
            MedianPrice: null,
            HighestBuyOrderPrice: null,
            SalesCountLast24Hours: null,
            ListingUrl: null,
            ObservedAtUtc: observedAtUtc,
            NextResumeCursor: null);
    }
}

/// <summary>The observations of one response and the number of rows that were skipped as malformed or invalid.</summary>
internal sealed record WaxpeerParseResult(IReadOnlyList<MarketplaceObservation> Observations, int SkippedRowCount);
