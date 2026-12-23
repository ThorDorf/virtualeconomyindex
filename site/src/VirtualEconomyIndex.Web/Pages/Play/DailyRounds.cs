namespace VirtualEconomyIndex.Web.Pages.Play;

/// <summary>
/// What the games with rounds of the day share. A round identifier is the day, such as 20261223, followed by two digits with
/// the number of the round on that day.
/// </summary>
public static class DailyRounds
{
    private const int RoundsPerDayFactor = 100;

    /// <summary>The day a round was drawn.</summary>
    public static DateOnly DayOf(int roundIdentifier)
    {
        var day = roundIdentifier / RoundsPerDayFactor;
        return new DateOnly(day / 10000, day / 100 % 100, day % 100);
    }

    /// <summary>The round everybody plays first on a day.</summary>
    public static int FirstOf(DateOnly day) => (((day.Year * 10000) + (day.Month * 100) + day.Day) * RoundsPerDayFactor) + 1;

    /// <summary>The round after <paramref name="roundIdentifier"/>: the next of its day, then the first of the day before. Null after the oldest.</summary>
    /// <param name="known">The stored rounds, newest first.</param>
    /// <param name="roundIdentifier">The round that was just played.</param>
    public static int? NextAfter(IReadOnlyList<int> known, int roundIdentifier)
    {
        ArgumentNullException.ThrowIfNull(known);
        if (known.Contains(roundIdentifier + 1))
        {
            return roundIdentifier + 1;
        }

        var earlier = known.Where(identifier => identifier / RoundsPerDayFactor < roundIdentifier / RoundsPerDayFactor).ToList();
        return earlier.Count == 0 ? null : earlier.Where(identifier => identifier / RoundsPerDayFactor == earlier[0] / RoundsPerDayFactor).Min();
    }

    /// <summary>The finalising step of SplitMix64. The framework promises no stable order for its own random numbers and hash codes.</summary>
    public static ulong Mix(ulong value)
    {
        value += 0x9E3779B97F4A7C15UL;
        value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
        value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
        return value ^ (value >> 31);
    }
}
