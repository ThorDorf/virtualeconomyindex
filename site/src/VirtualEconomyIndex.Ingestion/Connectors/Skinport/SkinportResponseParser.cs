using System.Text.Json;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.Skinport;

/// <summary>The observations of one response and the number of rows that were skipped.</summary>
public sealed record SkinportParseResult(IReadOnlyList<MarketplaceObservation> Observations, int SkippedRowCount)
{
    /// <summary>The price of each version that shares its market hash name with others, such as the ruby of a knife.</summary>
    public IReadOnlyDictionary<(string MarketHashName, string Version), decimal> VersionPrices { get; init; } = new Dictionary<(string, string), decimal>();
}

/// <summary>
/// Turns the <c>/v1/items</c> JSON array into observations (data sources section 2.3). Pure: no network, no database,
/// no currency conversion. Rows that share a market hash name (Doppler phases and similar variants) are merged into
/// one observation: the lowest non-null price and the sum of the quantities (procedure C6).
/// </summary>
public static class SkinportResponseParser
{
    public static async Task<SkinportParseResult> ParseAsync(Stream responseStream, DateTime observedAtUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(responseStream);
        if (observedAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("The observation time must be in Coordinated Universal Time.", nameof(observedAtUtc));
        }

        Dictionary<string, MergedRow> mergedRows = new(StringComparer.Ordinal);
        List<string> namesInOrder = [];
        Dictionary<(string, string), decimal> versionPrices = [];
        int skippedRowCount = 0;

        await foreach (JsonElement element in JsonSerializer.DeserializeAsyncEnumerable<JsonElement>(responseStream, cancellationToken: cancellationToken))
        {
            MarketplaceObservation? row = ReadRow(element, observedAtUtc, versionPrices);
            if (row is null)
            {
                skippedRowCount++;
                continue;
            }

            if (!mergedRows.TryGetValue(row.MarketHashName, out MergedRow? merged))
            {
                mergedRows[row.MarketHashName] = new MergedRow(row);
                namesInOrder.Add(row.MarketHashName);
                continue;
            }

            if (!string.Equals(merged.CurrencyCode, row.CurrencyCode, StringComparison.Ordinal))
            {
                skippedRowCount++;
                continue;
            }

            merged.Add(row);
        }

        List<MarketplaceObservation> observations = [];
        foreach (string name in namesInOrder)
        {
            observations.Add(mergedRows[name].ToObservation());
        }

        return new SkinportParseResult(observations, skippedRowCount) { VersionPrices = versionPrices };
    }

    private static MarketplaceObservation? ReadRow(JsonElement element, DateTime observedAtUtc, Dictionary<(string, string), decimal> versionPrices)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        SkinportItem? item;
        try
        {
            item = element.Deserialize<SkinportItem>();
        }
        catch (JsonException)
        {
            return null;
        }

        if (item is null
            || string.IsNullOrEmpty(item.MarketHashName)
            || string.IsNullOrEmpty(item.Currency))
        {
            return null;
        }

        // Quantity 0 means nothing is listed, so the lowest ask is null (data sources section 2.3).
        decimal? lowestPrice = item.Quantity == 0 ? null : item.MinimumPrice;
        if (item.Version is { Length: > 0 } version && VersionPrice(lowestPrice, item.SuggestedPrice) is { } versionPrice)
        {
            versionPrices[(item.MarketHashName, version)] = versionPrice;
        }

        MarketplaceObservation candidate = new(
            MarketHashName: item.MarketHashName,
            ExternalItemIdentifier: null,
            LowestPrice: lowestPrice,
            CurrencyCode: item.Currency,
            Quantity: item.Quantity,
            MedianPrice: item.MedianPrice,
            HighestBuyOrderPrice: null,
            SalesCountLast24Hours: null,
            ListingUrl: item.ItemPage,
            ObservedAtUtc: observedAtUtc,
            NextResumeCursor: null);

        return MarketplaceObservationValidator.IsValid(candidate, out _) ? candidate : null;
    }

    /// <summary>
    /// The lower of the cheapest offer and Skinport's own estimate: few pieces of a rare version are for sale, and one seller can ask anything.
    /// </summary>
    private static decimal? VersionPrice(decimal? lowestPrice, decimal? suggestedPrice) =>
        (lowestPrice, suggestedPrice) switch
        {
            ( > 0m, > 0m) => Math.Min(lowestPrice.Value, suggestedPrice.Value),
            ( > 0m, _) => lowestPrice,
            (_, > 0m) => suggestedPrice,
            _ => null,
        };

    /// <summary>Accumulates the rows of one market hash name.</summary>
    private sealed class MergedRow
    {
        private readonly MarketplaceObservation firstRow;
        private MarketplaceObservation lowestRow;
        private int? totalQuantity;

        public MergedRow(MarketplaceObservation firstRow)
        {
            this.firstRow = firstRow;
            lowestRow = firstRow;
            totalQuantity = firstRow.Quantity;
        }

        public string MarketHashName => firstRow.MarketHashName;

        public string CurrencyCode => firstRow.CurrencyCode;

        public void Add(MarketplaceObservation row)
        {
            if (row.Quantity is { } quantity)
            {
                totalQuantity = (totalQuantity ?? 0) + quantity;
            }

            if (row.LowestPrice is { } price && (lowestRow.LowestPrice is null || price < lowestRow.LowestPrice.Value))
            {
                lowestRow = row;
            }
        }

        public MarketplaceObservation ToObservation() => lowestRow with
        {
            Quantity = totalQuantity,
            MedianPrice = lowestRow.MedianPrice ?? firstRow.MedianPrice,
            ListingUrl = lowestRow.ListingUrl ?? firstRow.ListingUrl,
        };
    }
}
