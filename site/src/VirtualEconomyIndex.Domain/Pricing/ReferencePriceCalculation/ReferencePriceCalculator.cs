namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>
/// The one implementation of the neutral price of a variant: the median of eligible lowest asks
/// after the outlier rule of decision PROD-4 (product specification section 4).
/// </summary>
public static class ReferencePriceCalculator
{
    private const int MinimumAsksForOwnMedian = 3;
    private const int MaximumAsksForLowConfidence = 2;
    private const int MoneyDecimals = 4;

    /// <summary>The most the columns hold. Raw materials of a game are on sale by the billion, and one such item must not stop the calculation of all others.</summary>
    private const decimal MaximumListedValue = 9_999_999_999_999_999m;

    /// <summary>Calculates the reference price of one variant.</summary>
    /// <param name="asks">The lowest ask of each marketplace.</param>
    /// <param name="rule">Thresholds: maximum age (not negative), outlier factor (at least 1), minimum marketplaces (at least 1).</param>
    /// <param name="nowUtc">The time of the calculation.</param>
    /// <param name="previousDailyClose">The last daily close, used as the outlier centre when only 1 or 2 asks are eligible; above 0 when given.</param>
    public static ReferencePriceResult Calculate(
        IReadOnlyList<MarketplaceAsk> asks,
        ReferencePriceRule rule,
        DateTime nowUtc,
        decimal? previousDailyClose)
    {
        ArgumentNullException.ThrowIfNull(asks);
        ArgumentNullException.ThrowIfNull(rule);
        ValidateRule(rule);

        if (previousDailyClose is <= 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(previousDailyClose), previousDailyClose, "The previous daily close must be above 0 when given.");
        }

        List<MarketplaceAsk> eligible = [];

        foreach (MarketplaceAsk ask in asks)
        {
            ArgumentNullException.ThrowIfNull(ask, nameof(asks));

            if (IsEligible(ask, rule, nowUtc))
            {
                eligible.Add(ask);
            }
        }

        decimal? outlierCentre = eligible.Count >= MinimumAsksForOwnMedian
            ? Median(eligible)
            : eligible.Count > 0 ? previousDailyClose : null;

        List<MarketplaceAsk> remaining = [];
        List<short> excluded = [];

        foreach (MarketplaceAsk ask in eligible)
        {
            if (outlierCentre is decimal centre && IsOutlier(ask.LowestPrice, centre, rule.OutlierFactor))
            {
                excluded.Add(ask.MarketplaceIdentifier);
            }
            else
            {
                remaining.Add(ask);
            }
        }

        excluded.Sort();

        if (remaining.Count < rule.MinimumMarketplaces)
        {
            return new ReferencePriceResult(null, null, null, null, 0, 0, 0m, false, excluded.AsReadOnly());
        }

        MarketplaceAsk cheapest = remaining
            .OrderBy(ask => ask.LowestPrice)
            .ThenByDescending(ask => ask.LastSeenAtUtc)
            .ThenBy(ask => ask.MarketplaceIdentifier)
            .First();

        long totalQuantity = 0;
        decimal listedValue = 0m;

        foreach (MarketplaceAsk ask in remaining)
        {
            totalQuantity += ask.Quantity;
            listedValue += ask.LowestPrice * ask.Quantity;
        }

        return new ReferencePriceResult(
            Price: Math.Round(Median(remaining), rule.PriceDecimals, MidpointRounding.AwayFromZero),
            LowestPrice: cheapest.LowestPrice,
            HighestPrice: remaining.Max(ask => ask.LowestPrice),
            LowestMarketplaceIdentifier: cheapest.MarketplaceIdentifier,
            MarketplaceCount: remaining.Count,
            TotalQuantity: (int)Math.Min(totalQuantity, int.MaxValue),
            ListedValue: Math.Round(Math.Min(listedValue, MaximumListedValue), MoneyDecimals, MidpointRounding.AwayFromZero),
            IsLowConfidence: remaining.Count <= MaximumAsksForLowConfidence,
            ExcludedMarketplaceIdentifiers: excluded.AsReadOnly());
    }

    private static void ValidateRule(ReferencePriceRule rule)
    {
        if (rule.MaximumAge < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(rule), rule.MaximumAge, "The maximum age must not be negative.");
        }

        if (rule.OutlierFactor < 1m)
        {
            throw new ArgumentOutOfRangeException(nameof(rule), rule.OutlierFactor, "The outlier factor must be at least 1.");
        }

        if (rule.MinimumMarketplaces < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(rule), rule.MinimumMarketplaces, "The minimum number of marketplaces must be at least 1.");
        }
    }

    private static bool IsEligible(MarketplaceAsk ask, ReferencePriceRule rule, DateTime nowUtc) =>
        ask.IncludesInReferencePrice
        && nowUtc - ask.LastSeenAtUtc <= rule.MaximumAge
        && ask.Quantity >= 1
        && ask.LowestPrice > 0m;

    private static bool IsOutlier(decimal price, decimal centre, decimal factor) =>
        price > factor * centre || price < centre / factor;

    private static decimal Median(List<MarketplaceAsk> asks)
    {
        decimal[] prices = asks.Select(ask => ask.LowestPrice).Order().ToArray();
        int middle = prices.Length / 2;

        return prices.Length % 2 == 1
            ? prices[middle]
            : (prices[middle - 1] + prices[middle]) / 2m;
    }
}
