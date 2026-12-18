namespace VirtualEconomyIndex.Domain.Calculators.FloatRange;

/// <summary>The five exteriors of a Counter-Strike 2 skin (product specification section 5.2). The member names equal the exterior values of item variant attributes.</summary>
public enum WearBand
{
    /// <summary>Float 0.00 up to but not including 0.07.</summary>
    FactoryNew,

    /// <summary>Float 0.07 up to but not including 0.15.</summary>
    MinimalWear,

    /// <summary>Float 0.15 up to but not including 0.38.</summary>
    FieldTested,

    /// <summary>Float 0.38 up to but not including 0.45.</summary>
    WellWorn,

    /// <summary>Float 0.45 up to and including 1.00.</summary>
    BattleScarred,
}
