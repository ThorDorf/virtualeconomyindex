using System.Text.Json;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Connectors.CsFloat;

/// <summary>
/// Reads the CSFloat price list, a JSON array of <c>{ market_hash_name, quantity, min_price }</c>, into normalised
/// observations. Pure: a stream in, observations and a skipped-row count out. No database, no network, no currency
/// conversion. Rows that share a name become one observation: the lowest price and the summed quantity (procedure C6).
/// </summary>
internal static class CsFloatResponseParser
{
    /// <summary>The list names no currency; CSFloat states its prices in United States cents.</summary>
    public const string CurrencyCode = "USD";

    /// <exception cref="HttpRequestException">The response is not a JSON array.</exception>
    public static async Task<CsFloatParseResult> ParseAsync(Stream responseStream, decimal priceDivisor, DateTime observedAtUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(responseStream);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(priceDivisor, 0m);

        Dictionary<string, MarketplaceObservation> observationsByName = new(StringComparer.Ordinal);
        int skippedRowCount = 0;

        try
        {
            await foreach (JsonElement element in JsonSerializer
                .DeserializeAsyncEnumerable<JsonElement>(responseStream, cancellationToken: cancellationToken)
                .ConfigureAwait(false))
            {
                MarketplaceObservation? observation = ReadRow(element, priceDivisor, observedAtUtc);
                if (observation is null)
                {
                    skippedRowCount++;
                    continue;
                }

                observationsByName[observation.MarketHashName] =
                    observationsByName.TryGetValue(observation.MarketHashName, out MarketplaceObservation? existing)
                        ? Merge(existing, observation)
                        : observation;
            }
        }
        catch (JsonException exception)
        {
            throw new HttpRequestException("The CSFloat price list is not a valid JSON array.", exception);
        }

        return new CsFloatParseResult([.. observationsByName.Values], skippedRowCount);
    }

    /// <summary>Returns null for a row that is malformed or fails the shared validation.</summary>
    private static MarketplaceObservation? ReadRow(JsonElement element, decimal priceDivisor, DateTime observedAtUtc)
    {
        CsFloatPriceRow? row;
        try
        {
            row = element.Deserialize<CsFloatPriceRow>();
        }
        catch (JsonException)
        {
            return null;
        }

        if (string.IsNullOrEmpty(row?.MarketHashName))
        {
            return null;
        }

        MarketplaceObservation observation = new(
            MarketHashName: row.MarketHashName,
            ExternalItemIdentifier: null,
            // A name with nothing listed has no price, whatever number the list carries for it.
            LowestPrice: row.Quantity is > 0 ? row.MinimumPrice / priceDivisor : null,
            CurrencyCode: CurrencyCode,
            Quantity: row.Quantity,
            MedianPrice: null,
            HighestBuyOrderPrice: null,
            SalesCountLast24Hours: null,
            ListingUrl: null,
            ObservedAtUtc: observedAtUtc,
            NextResumeCursor: null);

        return MarketplaceObservationValidator.IsValid(observation, out _) ? observation : null;
    }

    private static MarketplaceObservation Merge(MarketplaceObservation first, MarketplaceObservation second) => first with
    {
        LowestPrice = first.LowestPrice is { } firstPrice && second.LowestPrice is { } secondPrice
            ? Math.Min(firstPrice, secondPrice)
            : first.LowestPrice ?? second.LowestPrice,
        Quantity = first.Quantity is null && second.Quantity is null
            ? null
            : (first.Quantity ?? 0) + (second.Quantity ?? 0),
    };
}

/// <summary>The observations of one response and the number of rows that were skipped as malformed or invalid.</summary>
internal sealed record CsFloatParseResult(IReadOnlyList<MarketplaceObservation> Observations, int SkippedRowCount);
