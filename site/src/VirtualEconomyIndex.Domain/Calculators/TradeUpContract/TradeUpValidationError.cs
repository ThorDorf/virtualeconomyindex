namespace VirtualEconomyIndex.Domain.Calculators.TradeUpContract;

/// <summary>The reasons a set of inputs is not a valid trade-up contract (product specification section 5.6).</summary>
public enum TradeUpValidationError
{
    /// <summary>There are not exactly ten inputs.</summary>
    NotTenInputs,

    /// <summary>The inputs do not all have the same rarity.</summary>
    MixedRarity,

    /// <summary>StatTrak and normal inputs are mixed.</summary>
    MixedStatTrak,

    /// <summary>At least one input is a Souvenir variant.</summary>
    SouvenirNotAllowed,

    /// <summary>At least one input is Covert or above; the 2025 rule for Covert inputs is not supported until verified.</summary>
    CovertNotSupported,

    /// <summary>At least one input float lies outside its own range, or the range itself is invalid.</summary>
    FloatOutsideRange,

    /// <summary>At least one collection of the inputs has no item one rarity above.</summary>
    NoOutcomes,
}
