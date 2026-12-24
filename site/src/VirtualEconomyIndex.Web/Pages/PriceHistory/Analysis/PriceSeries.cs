namespace VirtualEconomyIndex.Web.Pages.PriceHistory.Analysis;

/// <summary>One value per week, from <paramref name="FirstWeek"/> to the current week.</summary>
public sealed record PriceSeries(int FirstWeek, IReadOnlyList<double> Values)
{
    public int LastWeek => FirstWeek + Values.Count - 1;

    public double Last => Values[^1];

    public bool Has(int week) => week >= FirstWeek && week <= LastWeek;

    public double At(int week) => Values[week - FirstWeek];

    /// <summary>The factor from one week to another, or null when the series does not reach that far back.</summary>
    public double? Factor(int fromWeek, int toWeek) => Has(fromWeek) && Has(toWeek) ? At(toWeek) / At(fromWeek) : null;

    /// <summary>The same series counted in another one, which has to reach at least as far back.</summary>
    public PriceSeries In(PriceSeries unit)
    {
        ArgumentNullException.ThrowIfNull(unit);
        return new PriceSeries(FirstWeek, [.. Values.Select((value, index) => value / unit.At(FirstWeek + index))]);
    }

    /// <summary>The logarithm of the change of a week against the week before.</summary>
    public double Move(int week) => Math.Log(At(week) / At(week - 1));
}
