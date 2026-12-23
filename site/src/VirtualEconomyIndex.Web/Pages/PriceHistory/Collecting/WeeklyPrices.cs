using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Web.Pages.PriceHistory.Collecting;

/// <summary>Turns the published days of an item into weeks.</summary>
public static class WeeklyPrices
{
    /// <summary>Null when nothing is left of the history.</summary>
    public static CollectedPrices? From(IReadOnlyList<SourceDailyPoint> days, PriceHistoryGameOptions settings, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(days);
        ArgumentNullException.ThrowIfNull(settings);
        if (FirstDayOf(days, settings) is not { } firstDay)
        {
            return null;
        }

        var weeks = days.Where(day => day.Date >= firstDay && day.Price > 0m).GroupBy(day => PriceWeek.Of(day.Date)).ToDictionary(week => week.Key, week => week.OrderBy(day => day.Date).ToList());
        if (weeks.Count == 0)
        {
            return null;
        }

        var (firstWeek, lastWeek) = (weeks.Keys.Min(), weeks.Keys.Max());
        var prices = new List<decimal>();
        var trades = new List<long>();
        for (var week = firstWeek; week <= lastWeek; week++)
        {
            var known = weeks.GetValueOrDefault(week);
            prices.Add(known is null ? prices[^1] : known[^1].Price);
            trades.Add(known is null ? 0 : (long)known.Where(day => day.Volume > 0).Select(day => (double)day.Volume!).DefaultIfEmpty(0).Average());
        }

        var unsettled = firstDay > settings.FirstDay ? UnsettledWeeks(prices, settings) : 0;
        return new CollectedPrices(firstWeek + unsettled, prices[unsettled..], trades[unsettled..], today);
    }

    private static int UnsettledWeeks(List<decimal> prices, PriceHistoryGameOptions settings)
    {
        var limit = settings.SettledMovePercent / 100m;
        var latest = Math.Min(settings.MaximumSettlingWeeks, prices.Count - 1);
        for (var first = 0; first < latest; first++)
        {
            if (Enumerable.Range(first + 1, settings.SettledWeeks).All(week => week < prices.Count && Math.Abs((prices[week] / prices[week - 1]) - 1m) < limit))
            {
                return first;
            }
        }

        return latest;
    }

    private static DateOnly? FirstDayOf(IReadOnlyList<SourceDailyPoint> days, PriceHistoryGameOptions settings)
    {
        if (days.Count == 0)
        {
            return null;
        }

        var first = days[0].Date;
        if (first <= settings.FirstDay)
        {
            return settings.FirstDay;
        }

        if (first >= settings.FirstVolumeDay)
        {
            var firstTrade = days.FirstOrDefault(day => day.Volume > 0);
            if (firstTrade is null)
            {
                return null;
            }

            first = firstTrade.Date;
        }

        return first.AddDays(settings.SettlingWeeks * 7);
    }
}
