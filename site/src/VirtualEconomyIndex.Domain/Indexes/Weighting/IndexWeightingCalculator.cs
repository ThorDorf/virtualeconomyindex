namespace VirtualEconomyIndex.Domain.Indexes;

/// <summary>
/// Constituent weights at a rebalance and the units and divisor that keep the index value continuous
/// (product specification section 4.2).
/// </summary>
public static class IndexWeightingCalculator
{
    /// <summary>The number of decimals of a weight and of units (columns <c>weight DECIMAL(12,10)</c> and <c>units DECIMAL(24,10)</c>).</summary>
    public const int DecimalPlaces = 10;

    private const decimal HighPriceStart = 1_000_000m;
    private const decimal HighPriceUnitsScale = 1_000_000_000m;

    /// <summary>
    /// Weights proportional to the bases, capped at <paramref name="maximumWeight"/>. While any weight exceeds the cap it is set
    /// to the cap and the excess is spread over the uncapped weights in proportion to them, until none exceeds the cap.
    /// Weights are rounded to 10 decimals and the rounding remainder is added to the largest uncapped weight, so they sum to exactly 1.
    /// </summary>
    /// <param name="bases">The weighting bases, each greater than zero.</param>
    /// <param name="maximumWeight">The cap, greater than zero and at most 1.</param>
    /// <exception cref="ArgumentException">The number of bases times the cap is below 1, so no capped weights can sum to 1.</exception>
    public static IReadOnlyList<decimal> CappedProportionalWeights(IReadOnlyList<decimal> bases, decimal maximumWeight)
    {
        ArgumentNullException.ThrowIfNull(bases);
        if (bases.Count == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bases), "At least one basis is required.");
        }

        if (maximumWeight <= 0m || maximumWeight > 1m)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumWeight), maximumWeight, "The maximum weight must be greater than 0 and at most 1.");
        }

        for (int index = 0; index < bases.Count; index++)
        {
            if (bases[index] <= 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(bases), bases[index], "Every basis must be greater than 0.");
            }
        }

        if (bases.Count * maximumWeight < 1m)
        {
            throw new ArgumentException("The number of bases times the maximum weight must be at least 1.", nameof(maximumWeight));
        }

        int count = bases.Count;
        decimal[] weights = new decimal[count];
        bool[] isCapped = new bool[count];
        int cappedCount = 0;

        while (true)
        {
            // Spreading the excess over the uncapped weights in proportion to them keeps the uncapped weights
            // proportional to their bases, so they share what the capped weights leave.
            decimal uncappedBasisTotal = 0m;
            for (int index = 0; index < count; index++)
            {
                if (!isCapped[index])
                {
                    uncappedBasisTotal += bases[index];
                }
            }

            if (cappedCount == count)
            {
                // Only reachable when count × maximumWeight is 1: every weight is exactly the cap.
                Array.Fill(weights, maximumWeight);
                break;
            }

            decimal uncappedShare = 1m - (cappedCount * maximumWeight);
            bool anyExceeds = false;
            for (int index = 0; index < count; index++)
            {
                if (isCapped[index])
                {
                    weights[index] = maximumWeight;
                    continue;
                }

                weights[index] = bases[index] * uncappedShare / uncappedBasisTotal;
                if (weights[index] > maximumWeight)
                {
                    anyExceeds = true;
                }
            }

            if (!anyExceeds)
            {
                break;
            }

            for (int index = 0; index < count; index++)
            {
                if (!isCapped[index] && weights[index] > maximumWeight)
                {
                    isCapped[index] = true;
                    cappedCount++;
                }
            }
        }

        return RoundToSumOfOne(weights, isCapped);
    }

    /// <summary>
    /// <paramref name="count"/> equal weights, rounded to 10 decimals, with the rounding remainder added to the first so they sum to exactly 1.
    /// </summary>
    public static IReadOnlyList<decimal> EqualWeights(int count)
    {
        if (count < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(count), count, "At least one weight is required.");
        }

        decimal[] weights = new decimal[count];
        for (int index = 0; index < count; index++)
        {
            weights[index] = 1m / count;
        }

        return RoundToSumOfOne(weights, new bool[count]);
    }

    /// <summary>
    /// Fixes the units and divisor at a rebalance: <c>Units = Weight × Scale ÷ Price</c> (10 decimals) and
    /// <c>Divisor = (Σ Units × Price) ÷ indexValueAtRebalance</c>, so that <c>Σ Units × Price ÷ Divisor</c> equals the value at the
    /// rebalance and afterwards <c>Index(r) × Σ w × P(t) ÷ P(r)</c>. The scale is 1 unless a price reaches a million, as prices in
    /// game coins do (decision URL-3): without it the units of such a constituent would round to 0. The divisor cancels it out. Position 1 is the largest weight; ties by variant identifier.
    /// </summary>
    /// <param name="candidates">The constituents with their prices at the rebalance, each price greater than zero.</param>
    /// <param name="weights">One weight per candidate, in the same order, each between 0 and 1.</param>
    /// <param name="indexValueAtRebalance">The index value at the rebalance, greater than zero.</param>
    public static RebalanceResult Rebalance(IReadOnlyList<WeightingCandidate> candidates, IReadOnlyList<decimal> weights, decimal indexValueAtRebalance)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(weights);
        if (candidates.Count == 0 || candidates.Count > short.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(candidates), candidates.Count, $"Between 1 and {short.MaxValue} candidates are required.");
        }

        if (weights.Count != candidates.Count)
        {
            throw new ArgumentException("There must be exactly one weight per candidate.", nameof(weights));
        }

        if (indexValueAtRebalance <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(indexValueAtRebalance), indexValueAtRebalance, "The index value must be greater than 0.");
        }

        HashSet<int> variantIdentifiers = [];
        for (int index = 0; index < candidates.Count; index++)
        {
            WeightingCandidate candidate = candidates[index] ?? throw new ArgumentException("A candidate is missing.", nameof(candidates));
            if (!variantIdentifiers.Add(candidate.VariantIdentifier))
            {
                throw new ArgumentException($"Variant {candidate.VariantIdentifier} appears more than once.", nameof(candidates));
            }

            if (candidate.Price <= 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(candidates), candidate.Price, $"The price of variant {candidate.VariantIdentifier} must be greater than 0.");
            }

            if (weights[index] < 0m || weights[index] > 1m)
            {
                throw new ArgumentOutOfRangeException(nameof(weights), weights[index], "Every weight must be between 0 and 1.");
            }
        }

        decimal scale = candidates.Max(candidate => candidate.Price) >= HighPriceStart ? HighPriceUnitsScale : 1m;
        decimal[] units = new decimal[candidates.Count];
        decimal priceWeightedTotal = 0m;
        for (int index = 0; index < candidates.Count; index++)
        {
            units[index] = Math.Round(weights[index] * scale / candidates[index].Price, DecimalPlaces, MidpointRounding.AwayFromZero);
            priceWeightedTotal += units[index] * candidates[index].Price;
        }

        if (priceWeightedTotal <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(weights), "The weights must give the index a value greater than 0.");
        }

        decimal divisor = priceWeightedTotal / indexValueAtRebalance;

        int[] order = Enumerable.Range(0, candidates.Count)
            .OrderByDescending(index => weights[index])
            .ThenBy(index => candidates[index].VariantIdentifier)
            .ToArray();
        short[] positions = new short[candidates.Count];
        for (int rank = 0; rank < order.Length; rank++)
        {
            positions[order[rank]] = (short)(rank + 1);
        }

        RebalancedConstituent[] constituents = new RebalancedConstituent[candidates.Count];
        for (int index = 0; index < candidates.Count; index++)
        {
            constituents[index] = new RebalancedConstituent(candidates[index].VariantIdentifier, weights[index], units[index], positions[index]);
        }

        return new RebalanceResult(constituents, divisor);
    }

    private static decimal[] RoundToSumOfOne(decimal[] weights, bool[] isCapped)
    {
        decimal[] rounded = new decimal[weights.Length];
        decimal total = 0m;
        for (int index = 0; index < weights.Length; index++)
        {
            rounded[index] = Math.Round(weights[index], DecimalPlaces, MidpointRounding.AwayFromZero);
            total += rounded[index];
        }

        decimal remainder = 1m - total;
        if (remainder != 0m)
        {
            rounded[IndexOfLargestUncapped(rounded, isCapped)] += remainder;
        }

        return rounded;
    }

    /// <summary>The largest uncapped weight, the first on ties; the largest weight when every weight is capped.</summary>
    private static int IndexOfLargestUncapped(decimal[] weights, bool[] isCapped)
    {
        bool anyUncapped = Array.Exists(isCapped, capped => !capped);
        int largest = -1;
        for (int index = 0; index < weights.Length; index++)
        {
            if (anyUncapped && isCapped[index])
            {
                continue;
            }

            if (largest < 0 || weights[index] > weights[largest])
            {
                largest = index;
            }
        }

        return largest;
    }
}
