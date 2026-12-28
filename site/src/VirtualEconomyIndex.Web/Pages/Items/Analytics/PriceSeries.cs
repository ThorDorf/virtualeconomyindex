using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Pages.Items.Analytics;

/// <summary>The price of one day.</summary>
/// <param name="Date">The day.</param>
/// <param name="Price">Its closing price, or the current price on the last day.</param>
/// <param name="IsRead">False when no price was read that day: the price is then that of the day before, and says nothing about the day.</param>
public sealed record PriceDay(DateOnly Date, double Price, bool IsRead);

/// <summary>The change from the day before that was read to this one.</summary>
/// <param name="Index">The place of the day in the series.</param>
/// <param name="Percent">The change.</param>
/// <param name="Days">How many days lie between both, 1 unless days were not read.</param>
public sealed record DayChange(int Index, double Percent, int Days);

/// <summary>The change in one calendar month; the first one begins at the first price.</summary>
public sealed record MonthChange(DateOnly Month, double From, double To)
{
    public double Percent => (To / From - 1) * 100;
}

/// <summary>
/// The daily prices of one item and everything that can be read out of them. It only counts; the words and drawings are made elsewhere.
/// </summary>
public sealed class PriceSeries
{
    private const int DaysOfWeek = 7;

    /// <summary>Changes smaller than this are rounding.</summary>
    private const double Nothing = 1e-6;

    public PriceSeries(IReadOnlyList<PriceDay> days)
    {
        ArgumentNullException.ThrowIfNull(days);
        Days = days;
        Changes = [.. CountChanges(days)];
        HighestIndex = IndexOfExtreme(highest: true);
        LowestIndex = IndexOfExtreme(highest: false);
    }

    public IReadOnlyList<PriceDay> Days { get; }

    public IReadOnlyList<DayChange> Changes { get; }

    public int HighestIndex { get; }

    public int LowestIndex { get; }

    public int LastIndex => Days.Count - 1;

    public double Last => Days[^1].Price;

    /// <summary>The share of days on which the price did not move at all.</summary>
    public double StillShare => Changes.Count == 0 ? 1 : (double)Changes.Count(change => Math.Abs(change.Percent) < Nothing) / Changes.Count;

    public double ChangeSince(int index) => (Last / Days[index].Price - 1) * 100;

    /// <summary>The series without its first days, so that it covers <paramref name="count"/> days up to today.</summary>
    public PriceSeries Newest(int count) => Days.Count <= count + 1 ? this : new PriceSeries([.. Days.TakeLast(count + 1)]);

    /// <summary>The change of every month; a first month with few days is left out.</summary>
    public IReadOnlyList<MonthChange> Months(int fewestDaysOfFirst)
    {
        var months = new List<MonthChange>();
        double? before = null;
        foreach (var month in Days.GroupBy(day => new DateOnly(day.Date.Year, day.Date.Month, 1)))
        {
            var last = month.Last().Price;
            if (before is not null || month.Count() >= fewestDaysOfFirst)
            {
                months.Add(new MonthChange(month.Key, before ?? month.First().Price, last));
            }

            before = last;
        }

        return months;
    }

    /// <summary>For each day of the week, from Monday: how far its price usually is from the middle of the week around it, in percent.</summary>
    /// <param name="agreement">The share of weeks in which the usually cheapest day really was cheaper than the usually dearest one.</param>
    public IReadOnlyList<double> Weekdays(out double agreement)
    {
        const int Beside = DaysOfWeek / 2;
        var found = Enumerable.Range(0, DaysOfWeek).Select(_ => new List<(int Week, double Percent)>()).ToArray();
        for (var index = Beside; index < Days.Count - Beside; index++)
        {
            if (Days[index].IsRead)
            {
                var around = Days.Skip(index - Beside).Take(DaysOfWeek).Average(day => day.Price);
                found[Place(Days[index].Date)].Add((index / DaysOfWeek, (Days[index].Price / around - 1) * 100));
            }
        }

        var usual = found.Select(day => day.Count == 0 ? 0 : Median(day.Select(value => value.Percent))).ToList();
        var cheapest = found[usual.IndexOf(usual.Min())];
        var dearest = found[usual.IndexOf(usual.Max())].GroupBy(value => value.Week).ToDictionary(week => week.Key, week => week.First().Percent);
        var both = cheapest.Where(value => dearest.ContainsKey(value.Week)).ToList();
        agreement = both.Count == 0 ? 0 : (double)both.Count(value => value.Percent < dearest[value.Week]) / both.Count;
        return usual;
    }

    /// <summary>The place of a day in a week that starts on Monday.</summary>
    public static int Place(DateOnly date) => ((int)date.DayOfWeek + DaysOfWeek - 1) % DaysOfWeek;

    private int IndexOfExtreme(bool highest)
    {
        var best = 0;
        for (var index = 1; index < Days.Count; index++)
        {
            if (highest ? Days[index].Price > Days[best].Price : Days[index].Price <= Days[best].Price)
            {
                best = index;
            }
        }

        return best;
    }

    private static IEnumerable<DayChange> CountChanges(IReadOnlyList<PriceDay> days)
    {
        var before = 0;
        for (var index = 1; index < days.Count; index++)
        {
            if (days[index].IsRead)
            {
                yield return new DayChange(index, (days[index].Price / days[before].Price - 1) * 100, index - before);
                before = index;
            }
        }
    }

    public static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToList();
        return sorted.Count == 0 ? 0 : sorted[(sorted.Count - 1) / 2];
    }

    /// <summary>One price per day from the first to the last close. A day of a source that stood still counts as not read.</summary>
    /// <param name="points">The closes, oldest first.</param>
    /// <param name="unreadDays">Days on which prices were only repeated; a day with a new price counts all the same.</param>
    public static PriceSeries From(IReadOnlyList<ChartPoint> points, IReadOnlyCollection<DateOnly> unreadDays)
    {
        ArgumentNullException.ThrowIfNull(points);
        ArgumentNullException.ThrowIfNull(unreadDays);
        var filled = GapFiller.Fill(points);
        var days = new List<PriceDay>(filled.Count);
        foreach (var point in filled)
        {
            var price = (double)point.Value;
            var isRepeated = point.CarriedForward || (unreadDays.Contains(point.Date) && days.Count > 0 && Math.Abs(days[^1].Price - price) < Nothing * price);
            days.Add(new PriceDay(point.Date, price, !isRepeated || point == filled[^1]));
        }

        return new PriceSeries(days);
    }
}
