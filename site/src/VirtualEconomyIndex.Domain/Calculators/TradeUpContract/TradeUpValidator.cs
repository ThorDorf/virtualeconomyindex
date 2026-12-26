using VirtualEconomyIndex.Domain.Calculators.FloatRange;

namespace VirtualEconomyIndex.Domain.Calculators.TradeUpContract;

/// <summary>Checks the rules a set of inputs must meet to be a trade-up contract (product specification section 5.6).</summary>
public static class TradeUpValidator
{
    /// <summary>The number of inputs of a contract below Covert.</summary>
    public const int InputCount = 10;

    /// <summary>The number of Covert inputs for a knife or gloves (Counter-Strike 2 update of 22 October 2025).</summary>
    public const int CovertInputCount = 5;

    /// <summary>
    /// The rule violations of the inputs, each reported once, in the order of <see cref="TradeUpValidationError"/>; empty when valid.
    /// Souvenir inputs count as normal ones (Counter-Strike 2 update of 22 May 2026).
    /// </summary>
    public static IReadOnlyList<TradeUpValidationError> Validate(IReadOnlyList<TradeUpInput> inputs, TradeUpOptions options)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(options);
        foreach (TradeUpInput input in inputs)
        {
            ArgumentNullException.ThrowIfNull(input, nameof(inputs));
        }

        List<TradeUpValidationError> errors = [];

        if (inputs.Count != options.RequiredInputCount)
        {
            errors.Add(TradeUpValidationError.WrongInputCount);
        }

        if (inputs.Select(input => input.RarityRank).Distinct().Count() > 1)
        {
            errors.Add(TradeUpValidationError.MixedRarity);
        }

        if (inputs.Select(input => input.IsStatTrak).Distinct().Count() > 1)
        {
            errors.Add(TradeUpValidationError.MixedStatTrak);
        }

        if (inputs.Any(input => !IsFloatInsideValidRange(input)))
        {
            errors.Add(TradeUpValidationError.FloatOutsideRange);
        }

        return errors;
    }

    /// <summary>
    /// As <see cref="Validate(IReadOnlyList{TradeUpInput}, TradeUpOptions)"/>, and also reports
    /// <see cref="TradeUpValidationError.NoOutcomes"/> when a collection of the inputs has no candidate.
    /// </summary>
    public static IReadOnlyList<TradeUpValidationError> Validate(
        IReadOnlyList<TradeUpInput> inputs,
        IReadOnlyList<TradeUpOutcomeCandidate> candidates,
        TradeUpOptions options)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        foreach (TradeUpOutcomeCandidate candidate in candidates)
        {
            ArgumentNullException.ThrowIfNull(candidate, nameof(candidates));
        }

        List<TradeUpValidationError> errors = [.. Validate(inputs, options)];

        HashSet<string> candidateCollectionKeys = new(candidates.Select(candidate => candidate.CollectionKey), StringComparer.Ordinal);
        if (inputs.Any(input => !candidateCollectionKeys.Contains(input.CollectionKey)))
        {
            errors.Add(TradeUpValidationError.NoOutcomes);
        }

        return errors;
    }

    private static bool IsFloatInsideValidRange(TradeUpInput input)
    {
        bool rangeIsValid = input.MinimumFloat >= FloatRangeCalculator.MinimumFloat
            && input.MaximumFloat <= FloatRangeCalculator.MaximumFloat
            && input.MinimumFloat < input.MaximumFloat;

        return rangeIsValid && FloatRangeCalculator.IsWithinRange(input.FloatValue, input.MinimumFloat, input.MaximumFloat);
    }
}
