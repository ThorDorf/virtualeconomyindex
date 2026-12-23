using VirtualEconomyIndex.Domain.Calculators.FloatRange;
using VirtualEconomyIndex.Domain.Calculators.Shared;
using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;

namespace VirtualEconomyIndex.Domain.Calculators.TradeUpContract;

/// <summary>
/// Outcome odds, output float, expected value, profit and chance of profit of a ten-item trade-up contract
/// (product specification section 5.6, with profit, return on investment and chance of profit as in section 4.1).
/// </summary>
public static class TradeUpCalculator
{
    /// <summary>
    /// A normalised input float such as 0.1 ÷ 0.3 has no exact decimal form, so an output float of exactly 0.07 can come out
    /// as 0.0699…9. The exterior is looked up after rounding to this many decimals.
    /// </summary>
    private const int WearBandLookupDecimals = 20;

    /// <summary>
    /// Calculates the contract. Each candidate of a collection with <c>n</c> inputs and <c>m</c> candidates has probability
    /// <c>(n ÷ 10) × (1 ÷ m)</c>; its output float is <c>minimum + mean × (maximum − minimum)</c>.
    /// A candidate without a known float range keeps its probability and counts as not priced, so that the others are not overstated.
    /// Expected value and chance of profit are computed over one common denominator, so they are exact before the final rounding.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The inputs fail <see cref="TradeUpValidator.Validate(IReadOnlyList{TradeUpInput}, IReadOnlyList{TradeUpOutcomeCandidate}, TradeUpOptions)"/>,
    /// an input price is below 1 cent, a reference price is negative or a candidate float range is invalid.
    /// </exception>
    public static TradeUpResult Calculate(
        IReadOnlyList<TradeUpInput> inputs,
        IReadOnlyList<TradeUpOutcomeCandidate> candidates,
        TradeUpOptions options)
    {
        IReadOnlyList<TradeUpValidationError> errors = TradeUpValidator.Validate(inputs, candidates, options);
        if (errors.Count > 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(inputs),
                string.Join(", ", errors),
                "The inputs are not a valid trade-up contract.");
        }

        if (inputs.Any(input => input.PriceCents < 1))
        {
            throw new ArgumentOutOfRangeException(nameof(inputs), "Every input price must be at least 1 cent.");
        }

        long costCents = inputs.Sum(input => input.PriceCents);
        decimal meanFloat = MeanFloat(inputs, options.NormaliseInputFloats);

        // Collections in the order they first appear among the inputs, each with its input count and candidates.
        List<(int InputCount, List<TradeUpOutcomeCandidate> Candidates)> collections = inputs
            .GroupBy(input => input.CollectionKey, StringComparer.Ordinal)
            .Select(group => (
                group.Count(),
                candidates.Where(candidate => string.Equals(candidate.CollectionKey, group.Key, StringComparison.Ordinal)).ToList()))
            .ToList();

        // Probability of a candidate in collection c is n_c ÷ (10 × m_c) = weight_c ÷ commonDenominator.
        long commonDenominator = collections.Aggregate(1L, (accumulated, collection) =>
            LeastCommonMultiple(accumulated, (long)inputs.Count * collection.Candidates.Count));

        List<(TradeUpOutcome Outcome, long Weight)> weightedOutcomes = [];
        foreach ((int inputCount, List<TradeUpOutcomeCandidate> collectionCandidates) in collections)
        {
            long weight = inputCount * (commonDenominator / ((long)inputs.Count * collectionCandidates.Count));
            decimal probabilityPercent = weight * 100m / commonDenominator;

            foreach (TradeUpOutcomeCandidate candidate in collectionCandidates)
            {
                decimal? outputFloat = candidate is { MinimumFloat: { } minimumFloat, MaximumFloat: { } maximumFloat }
                    ? FloatRangeCalculator.MapToRange(meanFloat, minimumFloat, maximumFloat)
                    : null;
                WearBand? wearBand = outputFloat is { } knownFloat ? FloatRangeCalculator.GetWearBand(Math.Round(knownFloat, WearBandLookupDecimals)) : null;
                long? priceCents = wearBand is { } knownWearBand ? OutcomePriceCents(candidate, knownWearBand, options) : null;

                weightedOutcomes.Add((
                    new TradeUpOutcome(
                        candidate.ItemKey,
                        candidate.Name,
                        candidate.CollectionKey,
                        probabilityPercent,
                        outputFloat,
                        wearBand,
                        priceCents),
                    weight));
            }
        }

        List<TradeUpOutcome> outcomes = weightedOutcomes
            .Select(weighted => weighted.Outcome)
            .OrderByDescending(outcome => outcome.ProbabilityPercent)
            .ThenBy(outcome => outcome.Name, StringComparer.Ordinal)
            .ToList();

        int unpricedOutcomeCount = outcomes.Count(outcome => outcome.PriceCents is null);
        if (unpricedOutcomeCount > 0)
        {
            return new TradeUpResult(outcomes, meanFloat, costCents, null, null, null, null, unpricedOutcomeCount);
        }

        decimal weightedPriceSum = 0m;
        long profitableWeight = 0;
        foreach ((TradeUpOutcome outcome, long weight) in weightedOutcomes)
        {
            long priceCents = outcome.PriceCents!.Value;
            weightedPriceSum += (decimal)weight * priceCents;
            if (priceCents > costCents)
            {
                profitableWeight += weight;
            }
        }

        long expectedValueCents = CentRounding.RoundHalfUp(weightedPriceSum / commonDenominator);
        long profitCents = expectedValueCents - costCents;
        decimal returnOnInvestmentPercent = profitCents * 100m / costCents;
        decimal chanceOfProfitPercent = profitableWeight * 100m / commonDenominator;

        return new TradeUpResult(
            outcomes,
            meanFloat,
            costCents,
            expectedValueCents,
            profitCents,
            returnOnInvestmentPercent,
            chanceOfProfitPercent,
            0);
    }

    private static decimal MeanFloat(IReadOnlyList<TradeUpInput> inputs, bool normaliseInputFloats)
    {
        decimal sum = normaliseInputFloats
            ? inputs.Sum(input => (input.FloatValue - input.MinimumFloat) / (input.MaximumFloat - input.MinimumFloat))
            : inputs.Sum(input => input.FloatValue);

        return sum / inputs.Count;
    }

    private static long? OutcomePriceCents(TradeUpOutcomeCandidate candidate, WearBand wearBand, TradeUpOptions options)
    {
        if (!candidate.ReferencePriceCentsByWearBand.TryGetValue(wearBand, out long? referencePriceCents)
            || referencePriceCents is not long priceCents)
        {
            return null;
        }

        if (priceCents < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(candidate), priceCents, "A reference price cannot be negative.");
        }

        if (!options.ApplySteamFeeToOutcomes)
        {
            return priceCents;
        }

        if (priceCents < SteamMarketFeeCalculator.MinimumBuyerPriceCents(options.SteamRates))
        {
            return 0;
        }

        return SteamMarketFeeCalculator.FromBuyerPrice(priceCents, options.SteamRates).SellerReceivesCents;
    }

    private static long LeastCommonMultiple(long first, long second)
    {
        return first / GreatestCommonDivisor(first, second) * second;
    }

    private static long GreatestCommonDivisor(long first, long second)
    {
        while (second != 0)
        {
            (first, second) = (second, first % second);
        }

        return first;
    }
}
