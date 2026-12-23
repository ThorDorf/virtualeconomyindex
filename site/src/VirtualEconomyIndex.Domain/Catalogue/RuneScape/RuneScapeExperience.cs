namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>The experience each level of a skill takes, by the formula both RuneScape games use.</summary>
public static class RuneScapeExperience
{
    public const int HighestLevel = 99;

    /// <summary>The experience at which a level starts: 737,627 for level 70 and 13,034,431 for level 99.</summary>
    public static int ForLevel(int level)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(level, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(level, HighestLevel);

        var points = 0;
        for (var step = 1; step < level; step++)
        {
            points += (int)Math.Floor(step + (300 * Math.Pow(2, step / 7.0)));
        }

        return points / 4;
    }
}
