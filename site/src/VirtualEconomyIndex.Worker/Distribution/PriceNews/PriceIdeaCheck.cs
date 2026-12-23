namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>Decides from the prices whether an idea is still true.</summary>
public static class PriceIdeaCheck
{
    private const int NeighbourDays = 7;
    private const decimal OddDayMargin = 0.25m;

    /// <summary>How many times the first is the second, or null when that is outside the limits of the idea.</summary>
    public static decimal? Times(PriceIdeaOptions idea, decimal first, decimal second)
    {
        ArgumentNullException.ThrowIfNull(idea);
        var times = second > 0 ? first / second : 0;
        return times > 0 && times >= idea.MinimumTimes && times <= idea.MaximumTimes ? times : null;
    }

    /// <summary>A start on a day with a strange price would make a change that never was. The closes are oldest first.</summary>
    public static bool HasSoundStart(IReadOnlyList<decimal> closes)
    {
        ArgumentNullException.ThrowIfNull(closes);
        if (closes.Count < NeighbourDays)
        {
            return false;
        }

        var middle = closes.Take(NeighbourDays).Order().ElementAt(NeighbourDays / 2);
        return Math.Abs(closes[0] - middle) <= middle * OddDayMargin;
    }
}
