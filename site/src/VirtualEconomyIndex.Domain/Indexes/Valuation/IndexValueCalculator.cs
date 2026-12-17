namespace VirtualEconomyIndex.Domain.Indexes;

/// <summary>
/// The value of a chain-linked index from its constituents' units and prices, its coverage, the daily summary, and the removal of a
/// constituent that lost its price (product specification section 4.2; PROD-3).
/// </summary>
public static class IndexValueCalculator
{
    /// <summary>The number of decimals of the coverage percent (column <c>coverage_percent DECIMAL(5,2)</c>).</summary>
    public const int CoverageDecimalPlaces = 2;

    /// <summary>
    /// <c>Value = Σ Units × Price ÷ divisor</c>, rounded to <see cref="IndexValueRule.DecimalPlaces"/> half away from zero.
    /// <c>CoveragePercent</c> is the sum of the weights of the fresh constituents × 100, rounded to 2 decimals; the value is <c>null</c>
    /// when that rounded coverage is below <see cref="IndexValueRule.MinimumCoveragePercent"/> or any constituent has no price at all.
    /// <c>ConstituentsToRemove</c> lists the constituents that are not fresh and whose <c>DaysSinceLastPrice</c> is above
    /// <see cref="IndexValueRule.MaximumCarryForwardDays"/>.
    /// </summary>
    /// <param name="constituents">The constituents, at least one, each variant once.</param>
    /// <param name="divisor">The divisor fixed at the last rebalance, greater than 0.</param>
    /// <param name="rule">The thresholds.</param>
    public static IndexValueResult Calculate(IReadOnlyList<ConstituentPrice> constituents, decimal divisor, IndexValueRule rule)
    {
        ValidateConstituents(constituents);
        ValidateDivisor(divisor);
        ValidateRule(rule);

        decimal priceWeightedTotal = 0m;
        decimal freshWeight = 0m;
        bool everyConstituentHasPrice = true;
        List<int> constituentsToRemove = [];
        foreach (ConstituentPrice constituent in constituents)
        {
            if (constituent.Price is decimal price)
            {
                priceWeightedTotal += constituent.Units * price;
            }
            else
            {
                everyConstituentHasPrice = false;
            }

            if (constituent.IsFresh)
            {
                freshWeight += constituent.Weight;
            }
            else if (constituent.DaysSinceLastPrice > rule.MaximumCarryForwardDays)
            {
                constituentsToRemove.Add(constituent.VariantIdentifier);
            }
        }

        decimal coveragePercent = Math.Round(freshWeight * 100m, CoverageDecimalPlaces, MidpointRounding.AwayFromZero);
        decimal? value = everyConstituentHasPrice && coveragePercent >= rule.MinimumCoveragePercent
            ? Math.Round(priceWeightedTotal / divisor, rule.DecimalPlaces, MidpointRounding.AwayFromZero)
            : null;

        return new IndexValueResult(value, coveragePercent, (short)constituents.Count, constituentsToRemove);
    }

    /// <summary>
    /// Removes constituents and spreads their weight pro rata over the rest without a jump in the value. The unrounded value before
    /// the removal, <c>Σ Units × Price ÷ divisor</c> over every constituent, is kept; the new weight of each remaining constituent is its
    /// share of <c>Σ Units × Price</c> among the remaining ones (10 decimals, the rounding remainder added to the largest so they sum to
    /// exactly 1); the result is <see cref="IndexWeightingCalculator.Rebalance"/> with those weights at that value.
    /// </summary>
    /// <param name="constituents">The current constituents, each with a price (the last known one for a constituent that is not fresh).</param>
    /// <param name="variantIdentifiersToRemove">The variants to remove; each must be a constituent, and at least one constituent must remain.</param>
    /// <param name="divisor">The current divisor, greater than 0.</param>
    /// <returns>The remaining constituents, in input order, with their new weights, units and positions, and the new divisor.</returns>
    public static RebalanceResult RemoveConstituents(IReadOnlyList<ConstituentPrice> constituents, IReadOnlyCollection<int> variantIdentifiersToRemove, decimal divisor)
    {
        ValidateConstituents(constituents);
        ArgumentNullException.ThrowIfNull(variantIdentifiersToRemove);
        ValidateDivisor(divisor);

        HashSet<int> toRemove = [.. variantIdentifiersToRemove];
        foreach (int variantIdentifier in toRemove)
        {
            if (!constituents.Any(constituent => constituent.VariantIdentifier == variantIdentifier))
            {
                throw new ArgumentException($"Variant {variantIdentifier} is not a constituent.", nameof(variantIdentifiersToRemove));
            }
        }

        decimal priceWeightedTotal = 0m;
        List<ConstituentPrice> remaining = [];
        List<decimal> remainingPriceWeighted = [];
        foreach (ConstituentPrice constituent in constituents)
        {
            if (constituent.Price is not decimal price)
            {
                throw new ArgumentException($"Variant {constituent.VariantIdentifier} has no price, so the value before the removal is unknown.", nameof(constituents));
            }

            decimal priceWeighted = constituent.Units * price;
            priceWeightedTotal += priceWeighted;
            if (!toRemove.Contains(constituent.VariantIdentifier))
            {
                remaining.Add(constituent);
                remainingPriceWeighted.Add(priceWeighted);
            }
        }

        if (remaining.Count == 0)
        {
            throw new ArgumentException("At least one constituent must remain.", nameof(variantIdentifiersToRemove));
        }

        decimal remainingTotal = remainingPriceWeighted.Sum();
        if (remainingTotal <= 0m)
        {
            throw new ArgumentException("The remaining constituents must have a value greater than 0.", nameof(constituents));
        }

        decimal valueBeforeRemoval = priceWeightedTotal / divisor;

        decimal[] weights = new decimal[remaining.Count];
        decimal weightTotal = 0m;
        int largest = 0;
        for (int index = 0; index < remaining.Count; index++)
        {
            weights[index] = Math.Round(remainingPriceWeighted[index] / remainingTotal, IndexWeightingCalculator.DecimalPlaces, MidpointRounding.AwayFromZero);
            weightTotal += weights[index];
            if (weights[index] > weights[largest])
            {
                largest = index;
            }
        }

        weights[largest] += 1m - weightTotal;

        WeightingCandidate[] candidates = new WeightingCandidate[remaining.Count];
        for (int index = 0; index < remaining.Count; index++)
        {
            candidates[index] = new WeightingCandidate(remaining[index].VariantIdentifier, remainingPriceWeighted[index], remaining[index].Price!.Value);
        }

        return IndexWeightingCalculator.Rebalance(candidates, weights, valueBeforeRemoval);
    }

    /// <summary>The open (first), high and low of the hourly values of one day.</summary>
    /// <param name="hourlyValues">The hourly values in time order, at least one.</param>
    public static (decimal Open, decimal High, decimal Low) DailySummary(IReadOnlyList<decimal> hourlyValues)
    {
        ArgumentNullException.ThrowIfNull(hourlyValues);
        if (hourlyValues.Count == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(hourlyValues), hourlyValues.Count, "At least one hourly value is required.");
        }

        return (hourlyValues[0], hourlyValues.Max(), hourlyValues.Min());
    }

    private static void ValidateConstituents(IReadOnlyList<ConstituentPrice> constituents)
    {
        ArgumentNullException.ThrowIfNull(constituents);
        if (constituents.Count == 0 || constituents.Count > short.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(constituents), constituents.Count, $"Between 1 and {short.MaxValue} constituents are required.");
        }

        HashSet<int> variantIdentifiers = [];
        foreach (ConstituentPrice? constituent in constituents)
        {
            if (constituent is null)
            {
                throw new ArgumentException("A constituent is missing.", nameof(constituents));
            }

            if (!variantIdentifiers.Add(constituent.VariantIdentifier))
            {
                throw new ArgumentException($"Variant {constituent.VariantIdentifier} appears more than once.", nameof(constituents));
            }

            if (constituent.Units < 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(constituents), constituent.Units, $"The units of variant {constituent.VariantIdentifier} must be at least 0.");
            }

            if (constituent.Weight < 0m || constituent.Weight > 1m)
            {
                throw new ArgumentOutOfRangeException(nameof(constituents), constituent.Weight, $"The weight of variant {constituent.VariantIdentifier} must be between 0 and 1.");
            }

            if (constituent.Price is <= 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(constituents), constituent.Price, $"The price of variant {constituent.VariantIdentifier} must be greater than 0.");
            }

            if (constituent.IsFresh && constituent.Price is null)
            {
                throw new ArgumentException($"Variant {constituent.VariantIdentifier} is fresh but has no price.", nameof(constituents));
            }

            if (constituent.DaysSinceLastPrice < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(constituents), constituent.DaysSinceLastPrice, $"The days since the last price of variant {constituent.VariantIdentifier} must be at least 0.");
            }
        }
    }

    private static void ValidateDivisor(decimal divisor)
    {
        if (divisor <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(divisor), divisor, "The divisor must be greater than 0.");
        }
    }

    private static void ValidateRule(IndexValueRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        if (rule.MinimumCoveragePercent < 0m || rule.MinimumCoveragePercent > 100m)
        {
            throw new ArgumentOutOfRangeException(nameof(rule), rule.MinimumCoveragePercent, "The minimum coverage percent must be between 0 and 100.");
        }

        if (rule.DecimalPlaces < 0 || rule.DecimalPlaces > 28)
        {
            throw new ArgumentOutOfRangeException(nameof(rule), rule.DecimalPlaces, "The decimal places must be between 0 and 28.");
        }

        if (rule.MaximumCarryForwardDays < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(rule), rule.MaximumCarryForwardDays, "The maximum carry-forward days must be at least 0.");
        }
    }
}
