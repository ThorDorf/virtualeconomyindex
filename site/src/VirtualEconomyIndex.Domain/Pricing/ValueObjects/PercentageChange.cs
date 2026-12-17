namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>A change in percent, rounded to 4 decimals.</summary>
public readonly record struct PercentageChange(decimal Percent)
{
    public ChangeDirection Direction
    {
        get
        {
            decimal displayed = Math.Round(Percent, 1, MidpointRounding.AwayFromZero);
            if (displayed == 0m)
            {
                return ChangeDirection.Unchanged;
            }

            return displayed > 0m ? ChangeDirection.Up : ChangeDirection.Down;
        }
    }

    /// <summary>The change from <paramref name="earlier"/> to <paramref name="current"/>, or <c>null</c> when either is missing or the earlier value is not positive.</summary>
    public static PercentageChange? Between(decimal? current, decimal? earlier)
    {
        if (current is null || earlier is null || earlier <= 0m)
        {
            return null;
        }

        return new PercentageChange(
            Math.Round((current.Value / earlier.Value - 1m) * 100m, 4, MidpointRounding.AwayFromZero));
    }
}
