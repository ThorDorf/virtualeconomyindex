namespace VirtualEconomyIndex.Domain.Calculators.FloatRange;

/// <summary>Maps float values to exteriors and splits a float range into the exteriors it contains (product specification section 5.2).</summary>
public static class FloatRangeCalculator
{
    /// <summary>The lowest float value.</summary>
    public const decimal MinimumFloat = 0.00m;

    /// <summary>The highest float value.</summary>
    public const decimal MaximumFloat = 1.00m;

    private const decimal FactoryNewUpper = 0.07m;
    private const decimal MinimalWearUpper = 0.15m;
    private const decimal FieldTestedUpper = 0.38m;
    private const decimal WellWornUpper = 0.45m;

    private static readonly (WearBand WearBand, decimal Lower, decimal Upper)[] Bands =
    [
        (WearBand.FactoryNew, MinimumFloat, FactoryNewUpper),
        (WearBand.MinimalWear, FactoryNewUpper, MinimalWearUpper),
        (WearBand.FieldTested, MinimalWearUpper, FieldTestedUpper),
        (WearBand.WellWorn, FieldTestedUpper, WellWornUpper),
        (WearBand.BattleScarred, WellWornUpper, MaximumFloat),
    ];

    /// <summary>The exterior of a float value. The value must be from 0 to 1 inclusive.</summary>
    public static WearBand GetWearBand(decimal floatValue)
    {
        ValidateFloat(floatValue, nameof(floatValue));

        if (floatValue < FactoryNewUpper)
        {
            return WearBand.FactoryNew;
        }

        if (floatValue < MinimalWearUpper)
        {
            return WearBand.MinimalWear;
        }

        if (floatValue < FieldTestedUpper)
        {
            return WearBand.FieldTested;
        }

        if (floatValue < WellWornUpper)
        {
            return WearBand.WellWorn;
        }

        return WearBand.BattleScarred;
    }

    /// <summary>
    /// The exteriors that exist inside a float range, in order, each with its interval and its share of the range.
    /// The range must satisfy 0 ≤ minimum &lt; maximum ≤ 1. Exteriors with no width inside the range are omitted.
    /// </summary>
    public static IReadOnlyList<WearBandInterval> GetIntervals(decimal minimumFloat, decimal maximumFloat)
    {
        ValidateRange(minimumFloat, maximumFloat);

        decimal rangeWidth = maximumFloat - minimumFloat;
        List<WearBandInterval> intervals = [];

        foreach ((WearBand wearBand, decimal bandLower, decimal bandUpper) in Bands)
        {
            decimal lower = Math.Max(bandLower, minimumFloat);
            decimal upper = Math.Min(bandUpper, maximumFloat);

            if (upper <= lower)
            {
                continue;
            }

            decimal sharePercent = (upper - lower) / rangeWidth * 100m;
            intervals.Add(new WearBandInterval(wearBand, lower, upper, sharePercent));
        }

        return intervals;
    }

    /// <summary>True when the float value lies inside the range, both ends included. The range must satisfy 0 ≤ minimum &lt; maximum ≤ 1.</summary>
    public static bool IsWithinRange(decimal floatValue, decimal minimumFloat, decimal maximumFloat)
    {
        ValidateRange(minimumFloat, maximumFloat);

        return floatValue >= minimumFloat && floatValue <= maximumFloat;
    }

    /// <summary>Maps a raw float from 0 to 1 onto the range: <c>minimum + raw × (maximum − minimum)</c>. The range must satisfy 0 ≤ minimum &lt; maximum ≤ 1.</summary>
    public static decimal MapToRange(decimal rawFloat, decimal minimumFloat, decimal maximumFloat)
    {
        ValidateRange(minimumFloat, maximumFloat);
        ValidateFloat(rawFloat, nameof(rawFloat));

        return minimumFloat + rawFloat * (maximumFloat - minimumFloat);
    }

    private static void ValidateFloat(decimal floatValue, string parameterName)
    {
        if (floatValue < MinimumFloat || floatValue > MaximumFloat)
        {
            throw new ArgumentOutOfRangeException(parameterName, floatValue, "A float must be from 0.00 to 1.00 inclusive.");
        }
    }

    private static void ValidateRange(decimal minimumFloat, decimal maximumFloat)
    {
        ValidateFloat(minimumFloat, nameof(minimumFloat));
        ValidateFloat(maximumFloat, nameof(maximumFloat));

        if (minimumFloat >= maximumFloat)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumFloat), maximumFloat, "The maximum float must be above the minimum float.");
        }
    }
}
