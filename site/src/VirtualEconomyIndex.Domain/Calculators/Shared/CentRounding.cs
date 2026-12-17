namespace VirtualEconomyIndex.Domain.Calculators.Shared;

/// <summary>
/// Rounding of decimal amounts of cents to whole cents, half up (away from zero for non-negative input).
/// </summary>
public static class CentRounding
{
    /// <summary>Rounds a non-negative decimal amount of cents to a whole number of cents, midpoints up.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The amount is negative.</exception>
    public static long RoundHalfUp(decimal cents)
    {
        if (cents < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(cents), cents, "The amount of cents cannot be negative.");
        }

        return (long)Math.Round(cents, 0, MidpointRounding.AwayFromZero);
    }

    /// <summary>The percentage of an amount in cents, rounded half up to whole cents.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The result would be negative.</exception>
    public static long PercentOf(long cents, decimal percent)
    {
        return RoundHalfUp(cents * percent / 100m);
    }
}
