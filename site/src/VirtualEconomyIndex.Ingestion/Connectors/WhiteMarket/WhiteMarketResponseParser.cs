using System.Globalization;
using System.Text.Json;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.WhiteMarket;

/// <summary>
/// Reads the White.market price export (a JSON array, one element per item) into normalised observations.
/// Pure: a stream in, observations and a skipped-row count out. No database, no network, no currency conversion.
/// </summary>
internal static class WhiteMarketResponseParser
{
    /// <summary>The export prices are stated in United States dollars (data sources section 2.9).</summary>
    public const string CurrencyCode = "USD";

    public static async Task<WhiteMarketParseResult> ParseAsync(Stream responseStream, DateTime observedAtUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(responseStream);

        int skippedRowCount = 0;
        Dictionary<string, MergedItem> itemsByName = new(StringComparer.Ordinal);
        List<string> namesInOrder = [];

        await foreach (JsonElement element in JsonSerializer.DeserializeAsyncEnumerable<JsonElement>(responseStream, cancellationToken: cancellationToken))
        {
            if (!TryReadRow(element, out WhiteMarketPriceRow? row))
            {
                skippedRowCount++;
                continue;
            }

            MarketplaceObservation observation = new(
                MarketHashName: row!.MarketHashName,
                ExternalItemIdentifier: null,
                LowestPrice: row.Price,
                CurrencyCode: CurrencyCode,
                Quantity: row.ProductCount,
                MedianPrice: null,
                HighestBuyOrderPrice: null,
                SalesCountLast24Hours: null,
                ListingUrl: row.ProductLink,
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

        List<MarketplaceObservation> observations = [];
        foreach (string name in namesInOrder)
        {
            observations.Add(itemsByName[name].ToObservation(name, observedAtUtc));
        }

        return new WhiteMarketParseResult(observations, skippedRowCount);
    }

    /// <summary>
    /// Reads one element. A row without a usable <c>market_hash_name</c>, or with a price or count that is neither
    /// a number nor a numeric string, is malformed. A null or absent price or count is valid and stays null.
    /// </summary>
    internal static bool TryReadRow(JsonElement element, out WhiteMarketPriceRow? row)
    {
        row = null;
        if (element.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        if (!element.TryGetProperty("market_hash_name", out JsonElement nameElement)
            || nameElement.ValueKind != JsonValueKind.String
            || string.IsNullOrEmpty(nameElement.GetString()))
        {
            return false;
        }

        if (!TryReadDecimal(element, "price", out decimal? price)
            || !TryReadInteger(element, "market_product_count", out int? productCount))
        {
            return false;
        }

        string? productLink = element.TryGetProperty("market_product_link", out JsonElement linkElement)
            && linkElement.ValueKind == JsonValueKind.String
                ? linkElement.GetString()
                : null;

        row = new WhiteMarketPriceRow(nameElement.GetString()!, price, productCount, productLink);
        return true;
    }

    /// <summary>White.market documents the price as a value in United States dollars without saying whether it is a JSON string or number; both are accepted.</summary>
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

    /// <summary>
    /// Several rows for one name become one observation: the lowest non-null price, the sum of the non-null quantities
    /// (null when every quantity is null), and the listing link of the row that gave the lowest price (connector procedure C6).
    /// </summary>
    private sealed class MergedItem
    {
        private decimal? lowestPrice;
        private string? listingUrl;
        private int? quantitySum;
        private bool hasPrice;

        public void Add(MarketplaceObservation observation)
        {
            if (observation.Quantity is int quantity)
            {
                quantitySum = (quantitySum ?? 0) + quantity;
            }

            if (observation.LowestPrice is decimal price && (!hasPrice || price < lowestPrice!.Value))
            {
                lowestPrice = price;
                listingUrl = observation.ListingUrl;
                hasPrice = true;
            }
            else if (!hasPrice && listingUrl is null)
            {
                listingUrl = observation.ListingUrl;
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
            ListingUrl: listingUrl,
            ObservedAtUtc: observedAtUtc,
            NextResumeCursor: null);
    }
}

/// <summary>The observations of one response and the number of rows that were skipped as malformed or invalid.</summary>
internal sealed record WhiteMarketParseResult(IReadOnlyList<MarketplaceObservation> Observations, int SkippedRowCount);
