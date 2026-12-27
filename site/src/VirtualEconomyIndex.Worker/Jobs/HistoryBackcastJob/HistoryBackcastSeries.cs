using VirtualEconomyIndex.Domain.SourceHistory;

namespace VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;

/// <summary>The backcast days of one variant, as a pure function of the imported prices (task ING-066 step 2, decision DATA-10).</summary>
internal static class HistoryBackcastSeries
{
    /// <summary>The decimals of the price columns (<c>DECIMAL(18,4)</c>).</summary>
    private const int PriceDecimalPlaces = 4;

    private const string DollarCode = "USD";

    /// <summary>
    /// One row per day from the first point to the day before the first own close, from one source: the first in the priority with
    /// enough days and a price around the day of that close. Each price is the median of the days around it, because a single dear sale
    /// moves a day; a price of a game's own exchange is the average of all its trades and stays as it is, unless it is an outlier. The whole series is multiplied by own close / source price of the day of that close. Sources sit
    /// at different levels (the Steam Community Market above the cash marketplaces), so raw prices, or two sources in turn, would show
    /// moves that never happened. A day without a point repeats the day before, as <c>reference_price_daily</c> does everywhere.
    /// The history of a game's own exchange is neither smoothed nor scaled, because it is the exchange our prices come from; it needs no own close and
    /// then runs to the day before <paramref name="today"/>. It starts after the last gap longer than <see cref="HistoryBackcastJobOptions.MaximumGapDays"/>. Empty when no source fits. <paramref name="unconvertedCount"/> counts the points of the read sources without an exchange rate.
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
        var pricesBySource = new List<(List<(DateOnly Date, decimal Price, int Volume)> Prices, int? MaximumAnchorDistanceDays, int MinimumPriceDays)>();
        foreach (var sourceName in options.SourcePriority)
        {
            var isOwnExchange = pointsBySource[sourceName].Any() && pointsBySource[sourceName].All(point => point.CurrencyCode == SourcePriceDaily.GameCurrencyCode);
            var prices = new List<(DateOnly Date, decimal Price, int Volume)>();
            var windowDays = options.MedianSaleWindowDays;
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
                    if (point.PriceKind == SourcePriceKind.AverageSale)
                    {
                        windowDays = options.AverageSaleWindowDays;
                    }
                }
            }

            // The averages of a game's own exchange are its real prices: neither smoothed nor scaled. A rule for the source says that they are not.
            var rule = options.SourceRules.TryGetValue(sourceName, out var ruleOfSource) ? ruleOfSource : null;
            var isUsedAsIs = isOwnExchange && rule?.WindowDays is null && rule?.MaximumAnchorDistanceDays is null;
            pricesBySource.Add((isUsedAsIs ? AfterLastGap(WithoutOutliers(prices, rule?.MaximumOutlierFactor ?? options.MaximumOutlierFactor, rule?.OutlierNeighbourPrices ?? options.OutlierNeighbourPrices), firstOwnClose?.Day ?? today, options.MaximumGapDays) : SmoothToOwnLevel(prices, rule?.WindowDays ?? windowDays, rule?.MaximumAnchorDistanceDays ?? options.MaximumAnchorDistanceDays, rule?.MaximumOutlierFactor, firstOwnClose, options), isUsedAsIs ? null : rule?.MaximumAnchorDistanceDays ?? options.MaximumAnchorDistanceDays, rule?.MinimumPriceDays ?? options.MinimumPriceDays));
        }

        var mostDays = pricesBySource.Max(source => source.Prices.Count);
        foreach (var (prices, maximumAnchorDistanceDays, minimumPriceDays) in pricesBySource.OrderBy(source => source.Prices.Count * 100 < mostDays * options.MinimumShareOfDaysPercent))
        {
            if (prices.Count < minimumPriceDays)
            {
                continue;
            }

            if ((maximumAnchorDistanceDays is { } distance ? ScaleFactor(prices, firstOwnClose, distance, options.MaximumScaleFactor) : 1m) is not { } factor)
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

    /// <summary>Leaves out the prices far from the median of their neighbours. A lasting move stays, because its neighbours moved too.</summary>
    private static List<(DateOnly Date, decimal Price, int Volume)> WithoutOutliers(List<(DateOnly Date, decimal Price, int Volume)> prices, decimal? maximumFactor, int reach)
    {
        if (maximumFactor is not { } factor)
        {
            return prices;
        }

        return [.. prices.Where((price, index) =>
        {
            var median = Median(prices, Math.Max(0, index - reach), Math.Min(prices.Count, index + reach + 1));
            return price.Price <= median * factor && price.Price >= median / factor;
        })];
    }

    /// <summary>The prices since the last gap of more than <paramref name="maximumGapDays"/> days, none when the gap is right before <paramref name="endDay"/>.</summary>
    private static List<(DateOnly Date, decimal Price, int Volume)> AfterLastGap(List<(DateOnly Date, decimal Price, int Volume)> prices, DateOnly endDay, int? maximumGapDays)
    {
        if (maximumGapDays is null)
        {
            return prices;
        }

        var first = prices.Count(price => price.Date < endDay);
        for (var nextDay = endDay; first > 0 && nextDay.DayNumber - prices[first - 1].Date.DayNumber - 1 <= maximumGapDays; first--)
        {
            nextDay = prices[first - 1].Date;
        }

        return prices[first..];
    }

    private static decimal Median(List<(DateOnly Date, decimal Price, int Volume)> prices, int first, int end)
    {
        var window = prices[first..end].Select(price => price.Price).Order().ToList();
        return (window[(window.Count - 1) / 2] + window[window.Count / 2]) / 2m;
    }

    /// <summary>
    /// The median of the prices at most half a window before or after each day, and of at least <paramref name="minimumNeighbourPrices"/>
    /// prices on either side where there are so many; the volume stays that of the day.
    /// </summary>
    private static List<(DateOnly Date, decimal Price, int Volume)> Smooth(List<(DateOnly Date, decimal Price, int Volume)> prices, int windowDays, int minimumNeighbourPrices)
    {
        var reach = windowDays / 2;
        if (reach == 0 && minimumNeighbourPrices == 0)
        {
            return prices;
        }

        var smoothed = new List<(DateOnly Date, decimal Price, int Volume)>(prices.Count);
        var first = 0;
        var end = 0;
        for (var index = 0; index < prices.Count; index++)
        {
            var (date, _, volume) = prices[index];
            while (prices[first].Date.DayNumber < date.DayNumber - reach)
            {
                first++;
            }

            while (end < prices.Count && prices[end].Date.DayNumber <= date.DayNumber + reach)
            {
                end++;
            }

            smoothed.Add((date, Median(prices, Math.Max(0, Math.Min(first, index - minimumNeighbourPrices)), Math.Min(prices.Count, Math.Max(end, index + minimumNeighbourPrices + 1))), volume));
        }

        return smoothed;
    }

    /// <summary>
    /// The smoothed prices. Of an item that is sold once in a few days, two dear sales (a copy with rare gems) just before our first own close would
    /// lower its whole history by as much. So when its last level without the outliers lies nearer to that close, the outliers are left out: a real
    /// rise is in our own close too, and then they stay. Only for a source whose rule has a <see cref="HistoryBackcastSourceRule.MaximumOutlierFactor"/>.
    /// </summary>
    private static List<(DateOnly Date, decimal Price, int Volume)> SmoothToOwnLevel(
        List<(DateOnly Date, decimal Price, int Volume)> prices,
        int windowDays,
        int maximumAnchorDistanceDays,
        decimal? maximumOutlierFactor,
        FirstOwnClose? firstOwnClose,
        HistoryBackcastJobOptions options)
    {
        var all = Smooth(prices, windowDays, options.MinimumNeighbourPrices);
        if (maximumOutlierFactor is null)
        {
            return all;
        }

        var withoutOutliers = Smooth(WithoutOutliers(prices, maximumOutlierFactor, options.OutlierNeighbourPrices), windowDays, options.MinimumNeighbourPrices);
        return withoutOutliers.Count >= options.MinimumPriceDays && Distance(withoutOutliers) < Distance(all) ? withoutOutliers : all;

        decimal Distance(List<(DateOnly Date, decimal Price, int Volume)> candidate) =>
            ScaleFactor(candidate, firstOwnClose, maximumAnchorDistanceDays, decimal.MaxValue) is { } factor and > 0m ? Math.Max(factor, 1m / factor) : decimal.MaxValue;
    }

    /// <summary>
    /// Own close / the last source price up to its day, or the first after it when there is none before, at most
    /// <paramref name="maximumAnchorDistanceDays"/> away. Null without an own close or such a price, or when the two are so far apart that they cannot be the same item.
    /// </summary>
    private static decimal? ScaleFactor(List<(DateOnly Date, decimal Price, int Volume)> prices, FirstOwnClose? firstOwnClose, int maximumAnchorDistanceDays, decimal maximumScaleFactor)
    {
        if (firstOwnClose is null)
        {
            return null;
        }

        var near = prices.Where(price => Math.Abs(price.Date.DayNumber - firstOwnClose.Day.DayNumber) <= maximumAnchorDistanceDays).ToList();
        if (near.Count == 0)
        {
            return null;
        }

        var before = near.Where(price => price.Date <= firstOwnClose.Day).ToList();
        var factor = firstOwnClose.Price / (before.Count > 0 ? before[^1] : near[0]).Price;
        return factor <= maximumScaleFactor && factor >= 1m / maximumScaleFactor ? factor : null;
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
