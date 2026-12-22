using System.Globalization;
using System.Text.Json;

namespace VirtualEconomyIndex.Ingestion.Connectors.DMarket;

/// <summary>One title with its prices in units of <paramref name="CurrencyCode"/>, not in cents.</summary>
internal sealed record DMarketPrice(string Title, decimal? LowestPrice, decimal? HighestBuyOrderPrice, int? OfferCount, string CurrencyCode);

/// <summary>Pure parser of one <c>aggregated-prices</c> response (data sources section 2.5).</summary>
internal static class DMarketResponseParser
{
    public const string DollarCode = "USD";

    /// <summary>The prices of the response, one per title, and the number of malformed rows that were skipped.</summary>
    public static async Task<(IReadOnlyList<DMarketPrice> Prices, int SkippedRowCount)> ParseAsync(Stream response, int priceDivisor, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(priceDivisor);

        DMarketPriceResponse? body = await JsonSerializer.DeserializeAsync<DMarketPriceResponse>(response, cancellationToken: cancellationToken).ConfigureAwait(false);
        if (body?.AggregatedPrices is not { } rows)
        {
            // An answer without the list is not "no prices": it would leave a whole batch out without a trace.
            throw new HttpRequestException("The DMarket response has no aggregatedPrices list.");
        }

        List<DMarketPrice> prices = [];
        foreach (JsonElement row in rows)
        {
            if (TryRead(row, priceDivisor) is { } price)
            {
                prices.Add(price);
            }
        }

        // Several rows for one title are merged: the lowest offer, the highest order and the sum of the offers.
        return (
            [
                .. prices
                    .GroupBy(price => (price.Title, price.CurrencyCode))
                    .Select(group => new DMarketPrice(
                        group.Key.Title,
                        group.Min(price => price.LowestPrice),
                        group.Max(price => price.HighestBuyOrderPrice),
                        group.Any(price => price.OfferCount is not null) ? group.Sum(price => price.OfferCount) : null,
                        group.Key.CurrencyCode)),
            ],
            rows.Count - prices.Count);
    }

    private static DMarketPrice? TryRead(JsonElement element, int priceDivisor)
    {
        DMarketPriceRow? row;
        try
        {
            row = element.Deserialize<DMarketPriceRow>();
        }
        catch (JsonException)
        {
            return null;
        }

        if (row is null
            || string.IsNullOrWhiteSpace(row.Title)
            || !TryReadAmount(row.OfferBestPrice, priceDivisor, out decimal? lowestPrice)
            || !TryReadAmount(row.OrderBestPrice, priceDivisor, out decimal? highestBuyOrderPrice)
            || !TryReadCount(row.OfferCount, out int? offerCount))
        {
            return null;
        }

        // One observation has one currency: a row whose two prices disagree cannot be used.
        string? offerCurrency = lowestPrice is null ? null : row.OfferBestPrice!.Currency;
        string? orderCurrency = highestBuyOrderPrice is null ? null : row.OrderBestPrice!.Currency;
        if (offerCurrency is not null && orderCurrency is not null && !string.Equals(offerCurrency, orderCurrency, StringComparison.Ordinal))
        {
            return null;
        }

        return new DMarketPrice(row.Title, lowestPrice, highestBuyOrderPrice, offerCount, offerCurrency ?? orderCurrency ?? DollarCode);
    }

    /// <summary>An absent amount, empty text and zero mean that there is no offer or order; text that is not a whole number fails.</summary>
    private static bool TryReadAmount(DMarketAmount? amount, int priceDivisor, out decimal? price)
    {
        price = null;
        if (string.IsNullOrWhiteSpace(amount?.Amount))
        {
            return true;
        }

        if (!long.TryParse(amount.Amount, NumberStyles.None, CultureInfo.InvariantCulture, out long units))
        {
            return false;
        }

        if (units == 0)
        {
            return true;
        }

        price = (decimal)units / priceDivisor;
        return !string.IsNullOrWhiteSpace(amount.Currency);
    }

    private static bool TryReadCount(string? text, out int? count)
    {
        count = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int parsed))
        {
            return false;
        }

        count = parsed;
        return true;
    }
}
