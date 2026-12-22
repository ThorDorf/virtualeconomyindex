using VirtualEconomyIndex.Domain.SourceHistory;

namespace VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;

/// <summary>The backcast days of one variant, as a pure function of the imported prices (task ING-066 step 2, decision DATA-10).</summary>
internal static class HistoryBackcastSeries
{
    /// <summary>The decimals of the price columns (<c>DECIMAL(18,4)</c>).</summary>
    private const int PriceDecimalPlaces = 4;

    private const int AnchorPriceCount = 3;

    private const string DollarCode = "USD";

    /// <summary>
    /// One row per day from the first point to the day before the first own close, from one source: the first in the priority with
    /// a price around the day of that close. The whole series is multiplied by own close / source price of that day. Sources sit
    /// at different levels (the Steam Community Market above the cash marketplaces), so raw prices, or two sources in turn, would show
    /// moves that never happened. A day without a point repeats the day before, as <c>reference_price_daily</c> does everywhere.
    /// The history of a game's own exchange is not scaled, because it is the exchange our prices come from; it needs no own close and
    /// then runs to the day before <paramref name="today"/>. Empty when no source fits. <paramref name="unconvertedCount"/> counts the points of the read sources without an exchange rate.
    /// </summary>
    public static IReadOnlyList<BackcastDay> Create(
        int variantIdentifier,
        IEnumerable<BackcastSourcePoint> points,
        FirstOwnClose? firstOwnClose,
        DateOnly today,
        IReadOnlyDictionary<string, IReadOnlyList<(DateOnly Date, decimal UnitsPerUnitedStatesDollar)>> exchangeRates,
        HistoryBackcastJobOptions options,
        out int unconvertedCount)
    {
        ArgumentNullException.ThrowIfNull(points);
        ArgumentNullException.ThrowIfNull(options);
        unconvertedCount = 0;
        var pointsBySource = points.ToLookup(point => point.SourceName, StringComparer.Ordinal);
        foreach (var sourceName in options.SourcePriority)
        {
            var isOwnExchange = pointsBySource[sourceName].Any() && pointsBySource[sourceName].All(point => point.CurrencyCode == SourcePriceDaily.GameCurrencyCode);
            var prices = new List<(DateOnly Date, decimal Price, int Volume)>();
            foreach (var day in pointsBySource[sourceName].GroupBy(point => point.PriceDate).OrderBy(group => group.Key))
            {
                var point = day.OrderBy(candidate => candidate.PriceKind).First();
                if (ToDollars(point, exchangeRates, options.MaximumRateAgeDays) is not { } price)
                {
                    unconvertedCount++;
                }
                else if (price > 0m)
                {
                    prices.Add((day.Key, price, point.Volume ?? 0));
                }
            }

            if ((isOwnExchange ? 1m : ScaleFactor(prices, firstOwnClose, options)) is not { } factor)
            {
                continue;
            }

            var lastDay = (firstOwnClose?.Day ?? today).AddDays(-1);
            var days = new List<BackcastDay>();
            foreach (var (date, price, volume) in prices.Where(price => price.Date <= lastDay))
            {
                var scaled = Math.Round(price * factor, PriceDecimalPlaces, MidpointRounding.AwayFromZero);
                if (scaled > 0m)
                {
                    CarryForward(days, date.AddDays(-1));
                    days.Add(new BackcastDay(variantIdentifier, date, scaled, volume));
                }
            }

            CarryForward(days, lastDay);
            return days;
        }

        return [];
    }

    /// <summary>
    /// Own close / the median of the last three source prices up to its day, or of the first three after it when there is none before,
    /// all at most <c>MaximumAnchorDistanceDays</c> away: one odd sale must not set the level of a whole history. Null without an own close or such a price, or when the two are so far apart that they cannot be the same item.
    /// </summary>
    private static decimal? ScaleFactor(List<(DateOnly Date, decimal Price, int Volume)> prices, FirstOwnClose? firstOwnClose, HistoryBackcastJobOptions options)
    {
        if (firstOwnClose is null)
        {
            return null;
        }

        var near = prices.Where(price => Math.Abs(price.Date.DayNumber - firstOwnClose.Day.DayNumber) <= options.MaximumAnchorDistanceDays).ToList();
        if (near.Count == 0)
        {
            return null;
        }

        var before = near.Where(price => price.Date <= firstOwnClose.Day).TakeLast(AnchorPriceCount).ToList();
        var anchors = (before.Count > 0 ? before : [.. near.Take(AnchorPriceCount)]).Select(price => price.Price).Order().ToList();
        var median = (anchors[(anchors.Count - 1) / 2] + anchors[anchors.Count / 2]) / 2m;
        var factor = firstOwnClose.Price / median;
        return factor <= options.MaximumScaleFactor && factor >= 1m / options.MaximumScaleFactor ? factor : null;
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
