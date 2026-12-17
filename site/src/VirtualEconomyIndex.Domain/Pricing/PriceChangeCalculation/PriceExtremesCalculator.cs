namespace VirtualEconomyIndex.Domain.Pricing;

/// <summary>Finds the all-time high and low of a series of daily closes.</summary>
public static class PriceExtremesCalculator
{
    /// <summary>Returns the extremes of <paramref name="closes"/>, or <c>null</c> when the list is empty.</summary>
    public static PriceExtremes? Find(IReadOnlyList<DailyClose> closes)
    {
        ArgumentNullException.ThrowIfNull(closes);

        if (closes.Count == 0)
        {
            return null;
        }

        DailyClose high = closes[0];
        DailyClose low = closes[0];
        DateOnly firstObservationDate = closes[0].Date;

        for (int index = 1; index < closes.Count; index++)
        {
            DailyClose candidate = closes[index];

            if (candidate.Close > high.Close || (candidate.Close == high.Close && candidate.Date < high.Date))
            {
                high = candidate;
            }

            if (candidate.Close < low.Close || (candidate.Close == low.Close && candidate.Date < low.Date))
            {
                low = candidate;
            }

            if (candidate.Date < firstObservationDate)
            {
                firstObservationDate = candidate.Date;
            }
        }

        return new PriceExtremes(high, low, firstObservationDate);
    }
}
