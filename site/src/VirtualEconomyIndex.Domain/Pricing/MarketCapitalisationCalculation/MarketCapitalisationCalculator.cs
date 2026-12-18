namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>Listed market capitalisation of a variant and of a scope (product specification section 4).</summary>
public static class MarketCapitalisationCalculator
{
    private const int DecimalPlaces = 4;

    /// <summary>
    /// The listed supply: the median of the daily listing totals (even count: the mean of the two middle values),
    /// 0 for an empty list.
    /// </summary>
    public static decimal ListedSupply(IReadOnlyList<int> dailyListingTotals)
    {
        ArgumentNullException.ThrowIfNull(dailyListingTotals);

        if (dailyListingTotals.Count == 0)
        {
            return 0m;
        }

        int[] sorted = new int[dailyListingTotals.Count];
        for (int index = 0; index < sorted.Length; index++)
        {
            if (dailyListingTotals[index] < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(dailyListingTotals), "A daily listing total cannot be negative.");
            }

            sorted[index] = dailyListingTotals[index];
        }

        Array.Sort(sorted);

        int middle = sorted.Length / 2;
        return sorted.Length % 2 == 1
            ? sorted[middle]
            : ((decimal)sorted[middle - 1] + sorted[middle]) / 2m;
    }

    /// <summary>The reference price times the listed supply, or <c>null</c> without a price.</summary>
    public static decimal? VariantCapitalisation(decimal? referencePrice, decimal listedSupply)
    {
        if (referencePrice is < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(referencePrice), "A price cannot be negative.");
        }

        if (listedSupply < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(listedSupply), "A supply cannot be negative.");
        }

        return referencePrice is null
            ? null
            : Math.Round(referencePrice.Value * listedSupply, DecimalPlaces, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// The total over the variants that have a price from at least <paramref name="minimumMarketplaces"/> marketplaces.
    /// The estimated capitalisation is <c>null</c> when any of those variants has no estimated supply.
    /// </summary>
    public static CapitalisationTotal Total(IReadOnlyList<VariantCapitalisationInput> variants, int minimumMarketplaces)
    {
        ArgumentNullException.ThrowIfNull(variants);
        ArgumentOutOfRangeException.ThrowIfNegative(minimumMarketplaces);

        decimal listedValue = 0m;
        decimal estimatedCapitalisation = 0m;
        bool estimatedKnown = true;
        int pricedVariantCount = 0;

        foreach (VariantCapitalisationInput variant in variants)
        {
            if (variant.ReferencePrice is not decimal price || variant.MarketplaceCount < minimumMarketplaces)
            {
                continue;
            }

            pricedVariantCount++;
            listedValue += VariantCapitalisation(price, ListedSupply(variant.DailyListingTotals)) ?? 0m;

            if (variant.EstimatedSupply is long estimatedSupply)
            {
                if (estimatedSupply < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(variants), "An estimated supply cannot be negative.");
                }

                estimatedCapitalisation += price * estimatedSupply;
            }
            else
            {
                estimatedKnown = false;
            }
        }

        return new CapitalisationTotal(
            Math.Round(listedValue, DecimalPlaces, MidpointRounding.AwayFromZero),
            estimatedKnown ? Math.Round(estimatedCapitalisation, DecimalPlaces, MidpointRounding.AwayFromZero) : null,
            variants.Count,
            pricedVariantCount);
    }
}
