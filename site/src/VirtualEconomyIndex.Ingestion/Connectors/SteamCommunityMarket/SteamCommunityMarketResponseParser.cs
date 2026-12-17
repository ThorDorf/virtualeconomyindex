using System.Globalization;
using System.Text.Json;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.SteamCommunityMarket;

/// <summary>One parsed page: the observations without a cursor, the raw row count and the number of skipped rows.</summary>
internal sealed record SteamCommunityMarketPage(
    bool Success,
    int? TotalCount,
    int RawRowCount,
    int SkippedRowCount,
    IReadOnlyList<MarketplaceObservation> Observations);

/// <summary>Pure parser of one <c>market/search/render</c> response (data sources section 2.10).</summary>
internal static class SteamCommunityMarketResponseParser
{
    public const string CurrencyCode = "USD";

    private const int CentsPerDollar = 100;

    public static async Task<SteamCommunityMarketPage> ParseAsync(Stream utf8Json, DateTime observedAtUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(utf8Json);

        using JsonDocument document = await JsonDocument.ParseAsync(utf8Json, cancellationToken: cancellationToken).ConfigureAwait(false);
        JsonElement root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            return new SteamCommunityMarketPage(false, null, 0, 0, []);
        }

        bool success = root.TryGetProperty("success", out JsonElement successElement) && successElement.ValueKind == JsonValueKind.True;
        int? totalCount = root.TryGetProperty("total_count", out JsonElement totalElement) && totalElement.TryGetInt32(out int total) ? total : null;
        if (!success || !root.TryGetProperty("results", out JsonElement results) || results.ValueKind != JsonValueKind.Array)
        {
            return new SteamCommunityMarketPage(false, totalCount, 0, 0, []);
        }

        int rawRowCount = 0;
        int skippedRowCount = 0;
        Dictionary<string, MarketplaceObservation> byName = new(StringComparer.Ordinal);
        foreach (JsonElement element in results.EnumerateArray())
        {
            rawRowCount++;
            MarketplaceObservation? observation = ToObservation(element, observedAtUtc);
            if (observation is null)
            {
                skippedRowCount++;
                continue;
            }

            byName[observation.MarketHashName] = byName.TryGetValue(observation.MarketHashName, out MarketplaceObservation? existing)
                ? Merge(existing, observation)
                : observation;
        }

        return new SteamCommunityMarketPage(true, totalCount, rawRowCount, skippedRowCount, [.. byName.Values]);
    }

    private static MarketplaceObservation? ToObservation(JsonElement element, DateTime observedAtUtc)
    {
        SteamCommunityMarketSearchResult? row;
        try
        {
            row = element.Deserialize<SteamCommunityMarketSearchResult>();
        }
        catch (JsonException)
        {
            return null;
        }

        if (row is null || string.IsNullOrEmpty(row.HashName) || row.SellListings is null or < 0)
        {
            return null;
        }

        decimal? lowestPrice = null;
        if (row.SellListings > 0)
        {
            if (row.SellPrice is null or <= 0)
            {
                return null;
            }

            lowestPrice = Convert.ToDecimal(row.SellPrice.Value, CultureInfo.InvariantCulture) / CentsPerDollar;
        }

        return new MarketplaceObservation(
            MarketHashName: row.HashName,
            ExternalItemIdentifier: null,
            LowestPrice: lowestPrice,
            CurrencyCode: CurrencyCode,
            Quantity: row.SellListings,
            MedianPrice: null,
            HighestBuyOrderPrice: null,
            SalesCountLast24Hours: null,
            ListingUrl: null,
            ObservedAtUtc: observedAtUtc,
            NextResumeCursor: null);
    }

    private static MarketplaceObservation Merge(MarketplaceObservation first, MarketplaceObservation second)
    {
        decimal? lowestPrice = (first.LowestPrice, second.LowestPrice) switch
        {
            (null, var other) => other,
            (var other, null) => other,
            (var left, var right) => Math.Min(left!.Value, right!.Value),
        };
        return first with { LowestPrice = lowestPrice, Quantity = (first.Quantity ?? 0) + (second.Quantity ?? 0) };
    }
}
