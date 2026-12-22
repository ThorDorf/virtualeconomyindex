namespace VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;

/// <summary>The backcast days of one variant, as a pure function of the imported prices (task ING-066 step 2, decision DATA-10).</summary>
internal static class HistoryBackcastSeries
{
    /// <summary>The decimals of the price columns (<c>DECIMAL(18,4)</c>).</summary>
    private const int PriceDecimalPlaces = 4;

    private const string DollarCode = "USD";

    /// <summary>
    /// One row per day from the first usable point to <paramref name="lastDay"/>: the price of the first source in
    /// <paramref name="sourcePriority"/> that has a point on the day and a rate to convert it with. A day without one repeats the
    /// day before, as <c>reference_price_daily</c> does everywhere. <paramref name="unconvertedCount"/> counts the points left out
    /// because no exchange rate fits.
    /// </summary>
    public static IReadOnlyList<BackcastDay> Create(
        int variantIdentifier,
        IEnumerable<BackcastSourcePoint> points,
        IList<string> sourcePriority,
        IReadOnlyDictionary<string, IReadOnlyList<(DateOnly Date, decimal UnitsPerUnitedStatesDollar)>> exchangeRates,
        int maximumRateAgeDays,
        DateOnly lastDay,
        out int unconvertedCount)
    {
        ArgumentNullException.ThrowIfNull(points);
        unconvertedCount = 0;
        var days = new List<BackcastDay>();
        var pointsByDay = points
            .Where(point => point.PriceDate <= lastDay)
            .GroupBy(point => point.PriceDate)
            .OrderBy(group => group.Key);
        foreach (var group in pointsByDay)
        {
            foreach (var point in group.OrderBy(point => sourcePriority.IndexOf(point.SourceName)).ThenBy(point => point.PriceKind))
            {
                if (ToDollars(point, exchangeRates, maximumRateAgeDays) is not { } price)
                {
                    unconvertedCount++;
                    continue;
                }

                if (price <= 0m)
                {
                    continue;
                }

                CarryForward(days, group.Key.AddDays(-1));
                days.Add(new BackcastDay(variantIdentifier, group.Key, price, point.Volume ?? 0));
                break;
            }
        }

        CarryForward(days, lastDay);
        return days;
    }

    private static void CarryForward(List<BackcastDay> days, DateOnly lastDay)
    {
        while (days.Count > 0 && days[^1].PriceDate < lastDay)
        {
            days.Add(days[^1] with { PriceDate = days[^1].PriceDate.AddDays(1) });
        }
    }

    private static decimal? ToDollars(
        BackcastSourcePoint point,
        IReadOnlyDictionary<string, IReadOnlyList<(DateOnly Date, decimal UnitsPerUnitedStatesDollar)>> exchangeRates,
        int maximumRateAgeDays)
    {
        if (string.Equals(point.CurrencyCode, DollarCode, StringComparison.OrdinalIgnoreCase))
        {
            return point.PriceAmount;
        }

        if (!exchangeRates.TryGetValue(point.CurrencyCode, out var rates))
        {
            return null;
        }

        // A game's own currency has no rate: the price stays as it is (decision URL-3).
        if (rates.Count == 0)
        {
            return point.PriceAmount;
        }

        // Binary search for the last rate on or before the day of the price.
        var low = 0;
        var high = rates.Count;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (rates[middle].Date <= point.PriceDate)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        if (low == 0 || point.PriceDate.DayNumber - rates[low - 1].Date.DayNumber > maximumRateAgeDays)
        {
            return null;
        }

        return Math.Round(point.PriceAmount / rates[low - 1].UnitsPerUnitedStatesDollar, PriceDecimalPlaces, MidpointRounding.AwayFromZero);
    }
}
