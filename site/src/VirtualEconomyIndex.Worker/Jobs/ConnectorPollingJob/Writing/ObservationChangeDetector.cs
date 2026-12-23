using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;

/// <summary>
/// The pure part of <see cref="ObservationChangeWriter"/>: from the stored summaries, the exchange rates, the reference
/// prices and one poll it decides which rows to write (ING-017 step 3, rules c to g). It reads no database.
/// </summary>
internal static class ObservationChangeDetector
{
    /// <summary>Currency code of the United States dollar, the currency every stored price is in, except prices in a game's own currency (URL-3).</summary>
    public const string UnitedStatesDollarCode = "USD";

    /// <summary>Decimal places of every price column (<c>DECIMAL(18,4)</c>, data model section 2.2).</summary>
    private const int PriceDecimalPlaces = 4;

    /// <param name="batch">The poll.</param>
    /// <param name="summaries">Price and quantity of every stored summary of the marketplace, by variant (rule a).</param>
    /// <param name="unitsPerUnitedStatesDollarByCurrencyCode">The newest exchange rate per currency code (rule b); 1 for a game currency, whose prices are not converted.</param>
    /// <param name="referencePrices">The reference price of the variants of the batch that at least 2 marketplaces agree on, by variant (rule b).</param>
    /// <param name="outlierRejectionFactor"><c>Ingestion:OutlierRejectionFactor</c> (rule d).</param>
    public static ObservationChangeDetection Detect(
        PollBatch batch,
        IReadOnlyDictionary<int, ListingSummaryState> summaries,
        IReadOnlyDictionary<string, decimal> unitsPerUnitedStatesDollarByCurrencyCode,
        IReadOnlyDictionary<int, decimal> referencePrices,
        decimal outlierRejectionFactor)
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(summaries);
        ArgumentNullException.ThrowIfNull(unitsPerUnitedStatesDollarByCurrencyCode);
        ArgumentNullException.ThrowIfNull(referencePrices);

        var currentStates = new Dictionary<int, ListingSummaryState>(summaries);
        var observedVariants = new HashSet<int>();
        var observationRows = new List<PriceObservationRow>();
        var summaryRows = new Dictionary<int, TimedListingSummaryRow>();
        var rejectedObservations = new List<RejectedObservation>();
        var changed = 0;
        var unconvertible = 0;
        var delisted = 0;
        var withheld = 0;

        foreach (var matched in batch.Observations)
        {
            var variantIdentifier = matched.VariantIdentifier;
            var observation = matched.Observation;
            observedVariants.Add(variantIdentifier);

            // Rule c: convert to United States dollars, rounded to the 4 decimals of the columns (step 4).
            if (!TryConvert(observation, unitsPerUnitedStatesDollarByCurrencyCode, out var prices))
            {
                unconvertible++;
                continue;
            }

            // Rule d: ingestion outlier rule of PROD-4. A variant without a reference price accepts every price, unless the source
            // requires one: then a price that is missing, rejected or not comparable also takes the stored price away.
            var hasReferencePrice = referencePrices.TryGetValue(variantIdentifier, out var referencePrice);
            var quantity = observation.Quantity;
            var listingUrl = observation.ListingUrl;
            var salesCountLast24Hours = observation.SalesCountLast24Hours;
            var isRejected = prices.LowestPrice is { } price && hasReferencePrice && IsOutlier(price, referencePrice, outlierRejectionFactor);
            if (isRejected)
            {
                rejectedObservations.Add(new RejectedObservation(observation.MarketHashName, prices.LowestPrice!.Value, referencePrice));
            }

            if (batch.RequiresReferencePrice && (isRejected || !hasReferencePrice || prices.LowestPrice is null))
            {
                if (!hasReferencePrice && prices.LowestPrice is not null)
                {
                    withheld++;
                }

                if (!currentStates.TryGetValue(variantIdentifier, out var stored) || !IsListed(stored))
                {
                    continue;
                }

                prices = default;
                quantity = 0;
                listingUrl = null;
                salesCountLast24Hours = null;
            }
            else if (isRejected)
            {
                continue;
            }

            // Rule e: changed when the variant has no summary or price or quantity differ.
            var observedAtUtc = ToWholeSeconds(observation.ObservedAtUtc);
            var isChanged = !currentStates.TryGetValue(variantIdentifier, out var state)
                || state.LowestPrice != prices.LowestPrice
                || state.Quantity != quantity;

            // Rule f: changed rows become observations; every accepted row updates the summary.
            if (isChanged)
            {
                observationRows.Add(new PriceObservationRow(variantIdentifier, batch.MarketplaceIdentifier, observedAtUtc, prices.LowestPrice, quantity));
                currentStates[variantIdentifier] = new ListingSummaryState(prices.LowestPrice, quantity);
                changed++;
            }

            // A variant seen twice in one poll keeps one summary row: the last accepted values, changed when any row changed.
            var hasChangedInBatch = isChanged || (summaryRows.TryGetValue(variantIdentifier, out var earlier) && earlier.Row.HasChanged);
            summaryRows[variantIdentifier] = new TimedListingSummaryRow(
                new ListingSummaryRow(
                    variantIdentifier,
                    prices.LowestPrice,
                    quantity,
                    prices.MedianPrice,
                    prices.HighestBuyOrderPrice,
                    salesCountLast24Hours,
                    listingUrl,
                    hasChangedInBatch,
                    observation.ReportedAtUtc is { } reportedAtUtc ? ToWholeSeconds(reportedAtUtc) : null),
                observedAtUtc);
        }

        // Rule g: in a complete snapshot, a listed variant that the poll did not contain is delisted.
        if (batch.IsCompleteSnapshot)
        {
            var delistedAtUtc = ToWholeSeconds(batch.PollStartedAtUtc);
            foreach (var (variantIdentifier, state) in summaries.OrderBy(pair => pair.Key))
            {
                if (observedVariants.Contains(variantIdentifier) || !IsListed(state))
                {
                    continue;
                }

                observationRows.Add(new PriceObservationRow(variantIdentifier, batch.MarketplaceIdentifier, delistedAtUtc, null, 0));
                summaryRows[variantIdentifier] = new TimedListingSummaryRow(
                    new ListingSummaryRow(variantIdentifier, null, 0, null, null, null, null, HasChanged: true),
                    delistedAtUtc);
                delisted++;
            }
        }

        var summaryGroups = summaryRows.Values
            .GroupBy(row => row.SeenAtUtc)
            .OrderBy(group => group.Key)
            .Select(group => new ListingSummaryGroup(group.Key, group.Select(row => row.Row).ToList()))
            .ToList();

        return new ObservationChangeDetection(
            observationRows,
            summaryGroups,
            rejectedObservations,
            new PollWriteResult(batch.Observations.Count, changed, rejectedObservations.Count, unconvertible, delisted, withheld));
    }

    /// <summary>True when the price is above reference × factor or below reference ÷ factor; exactly the factor is accepted.</summary>
    public static bool IsOutlier(decimal price, decimal referencePrice, decimal outlierRejectionFactor) =>
        price > referencePrice * outlierRejectionFactor || price < referencePrice / outlierRejectionFactor;

    /// <summary>Cuts a time to whole seconds, because <c>observed_at_utc</c> and the summary times are <c>DATETIME(0)</c>.</summary>
    public static DateTime ToWholeSeconds(DateTime value)
    {
        var utc = value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : DateTime.SpecifyKind(value, DateTimeKind.Utc);
        return new DateTime(utc.Ticks - (utc.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);
    }

    private static bool IsListed(ListingSummaryState state) => state.LowestPrice is not null || state.Quantity > 0;

    private static bool TryConvert(
        MarketplaceObservation observation,
        IReadOnlyDictionary<string, decimal> unitsPerUnitedStatesDollarByCurrencyCode,
        out ConvertedPrices prices)
    {
        var unitsPerUnitedStatesDollar = 1m;
        var hasPrice = observation.LowestPrice is not null || observation.MedianPrice is not null || observation.HighestBuyOrderPrice is not null;
        if (hasPrice && !string.Equals(observation.CurrencyCode, UnitedStatesDollarCode, StringComparison.OrdinalIgnoreCase))
        {
            if (!unitsPerUnitedStatesDollarByCurrencyCode.TryGetValue(observation.CurrencyCode, out unitsPerUnitedStatesDollar)
                || unitsPerUnitedStatesDollar <= 0m)
            {
                prices = default;
                return false;
            }
        }

        prices = new ConvertedPrices(
            Convert(observation.LowestPrice, unitsPerUnitedStatesDollar),
            Convert(observation.MedianPrice, unitsPerUnitedStatesDollar),
            Convert(observation.HighestBuyOrderPrice, unitsPerUnitedStatesDollar));
        return true;
    }

    private static decimal? Convert(decimal? price, decimal unitsPerUnitedStatesDollar) =>
        price is { } value ? Math.Round(value / unitsPerUnitedStatesDollar, PriceDecimalPlaces, MidpointRounding.AwayFromZero) : null;

    private readonly record struct ConvertedPrices(decimal? LowestPrice, decimal? MedianPrice, decimal? HighestBuyOrderPrice);

    private sealed record TimedListingSummaryRow(ListingSummaryRow Row, DateTime SeenAtUtc);
}

/// <summary>What <see cref="ObservationChangeDetector"/> decided for one poll.</summary>
/// <param name="ObservationRows">Rows for <c>price_observations</c>: changed rows and delistings.</param>
/// <param name="SummaryGroups">Rows for <c>marketplace_listing_summaries</c>, one group per seen time, oldest first.</param>
/// <param name="RejectedObservations">Observations rejected by the outlier rule, in arrival order.</param>
/// <param name="Result">The counts of the poll.</param>
internal sealed record ObservationChangeDetection(
    IReadOnlyList<PriceObservationRow> ObservationRows,
    IReadOnlyList<ListingSummaryGroup> SummaryGroups,
    IReadOnlyList<RejectedObservation> RejectedObservations,
    PollWriteResult Result);

/// <summary>Summary rows that share one seen time, written by one call of <c>IMarketplaceListingSummaryWriter.UpsertAsync</c>.</summary>
internal sealed record ListingSummaryGroup(DateTime SeenAtUtc, IReadOnlyList<ListingSummaryRow> Rows);

/// <summary>An observation rejected by the ingestion outlier rule, with its dollar price.</summary>
internal sealed record RejectedObservation(string MarketHashName, decimal Price, decimal ReferencePrice);
