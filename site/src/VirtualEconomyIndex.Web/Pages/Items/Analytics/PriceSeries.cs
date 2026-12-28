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

/// <summary>What stands out in a price: a sentence in the texts, how striking it is from 0 to 100, and the days it speaks of.</summary>
/// <param name="TextKey">The key of the sentence.</param>
/// <param name="Score">How striking it is.</param>
/// <param name="From">The first day it speaks of.</param>
/// <param name="To">The last day.</param>
/// <param name="Amount">The number in the sentence: percent, times or weeks.</param>
public sealed record PriceFinding(string TextKey, double Score, int From, int To, double Amount);

/// <summary>
/// The daily prices of one item and everything that can be read out of them. It only counts; the words and drawings are made elsewhere.
/// </summary>
public sealed class PriceSeries
{
    private const int DaysOfWeek = 7;

    /// <summary>A price that takes longer to come back tells of the year, not of a crash.</summary>
    private const int LongestRoundTripDays = 120;

    /// <summary>Changes smaller than this are rounding.</summary>
    private const double Nothing = 1e-6;

    public PriceSeries(IReadOnlyList<PriceDay> days)
    {
        ArgumentNullException.ThrowIfNull(days);
        Days = days;
        Changes = [.. CountChanges(days)];
        // The price of a day that only one odd offer made is not the price of its week.
        Calm = [.. days.Select((_, index) => Median(days.Skip(Math.Max(0, index - 1)).Take(index == 0 || index == days.Count - 1 ? 2 : 3).Select(day => day.Price)))];
        HighestIndex = IndexOfExtreme(highest: true);
        LowestIndex = IndexOfExtreme(highest: false);
    }

    public IReadOnlyList<PriceDay> Days { get; }

    public IReadOnlyList<DayChange> Changes { get; }

    /// <summary>The middle price of each day and the days beside it.</summary>
    public IReadOnlyList<double> Calm { get; }

    public int HighestIndex { get; }

    public int LowestIndex { get; }

    public int LastIndex => Days.Count - 1;

    public double Last => Days[^1].Price;

    /// <summary>The share of days on which the price did not move at all.</summary>
    public double StillShare => Changes.Count == 0 ? 1 : (double)Changes.Count(change => Math.Abs(change.Percent) < Nothing) / Changes.Count;

    public double ChangeSince(int index) => (Last / Days[index].Price - 1) * 100;

    /// <summary>The series without its first days, so that it covers <paramref name="count"/> days up to today.</summary>
    public PriceSeries Newest(int count) => Days.Count <= count + 1 ? this : new PriceSeries([.. Days.TakeLast(count + 1)]);

    /// <summary>The change over seven days, for every day that has both ends.</summary>
    public IReadOnlyList<double> WeekChanges() =>
    [
        .. Enumerable.Range(DaysOfWeek, Math.Max(0, Days.Count - DaysOfWeek))
            .Where(index => Days[index].IsRead && Days[index - DaysOfWeek].IsRead)
            .Select(index => (Days[index].Price / Days[index - DaysOfWeek].Price - 1) * 100),
    ];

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

    /// <summary>The longest run of days that all went one way: positive for up, negative for down.</summary>
    public (int Length, int LastIndex) LongestRun()
    {
        var best = (Length: 0, LastIndex: 0);
        var run = 0;
        foreach (var change in Changes)
        {
            var way = Math.Abs(change.Percent) < Nothing ? 0 : Math.Sign(change.Percent);
            run = way == 0 || change.Days > 1 ? 0 : Math.Sign(run) == way ? run + way : way;
            if (Math.Abs(run) > Math.Abs(best.Length))
            {
                best = (run, change.Index);
            }
        }

        return best;
    }

    /// <summary>The number of weeks in a row, up to today, that went one way: positive for up, negative for down.</summary>
    public int WeeksInARow()
    {
        var weeks = 0;
        for (var end = LastIndex; end - DaysOfWeek >= 0; end -= DaysOfWeek)
        {
            var way = Math.Sign(Math.Round((Calm[end] / Calm[end - DaysOfWeek] - 1) * 100, 1));
            if (way == 0 || (weeks != 0 && Math.Sign(weeks) != way))
            {
                break;
            }

            weeks += way;
        }

        return weeks;
    }

    /// <summary>The most striking thing about the line, by the rules in the settings; there always is one.</summary>
    public PriceFinding Strongest(ItemAnalyticsOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return Findings(options).MaxBy(finding => finding.Score)!;
    }

    private IEnumerable<PriceFinding> Findings(ItemAnalyticsOptions options)
    {
        var whole = ChangeSince(0);
        yield return Math.Abs(whole) < options.StillPercent
            ? new PriceFinding("Still", 8, 0, LastIndex, whole)
            : new PriceFinding(whole > 0 ? "UpOver" : "DownOver", 10 + Math.Min(20, Math.Abs(whole) / 2), 0, LastIndex, Math.Abs(whole));

        var highest = Calm.Max();
        var lowest = Calm.Min();
        var height = (highest / lowest - 1) * 100;
        if (height < options.SmallestStoryPercent)
        {
            yield break;
        }

        // A record is only a record when the price has seen something else for a while.
        if (Days.Count > options.RecordFewestDays)
        {
            if (Last <= Days[LowestIndex].Price * 1.002)
            {
                yield return new PriceFinding("LowestNow", 58 + Math.Min(30, height / 4), HighestIndex, LastIndex, 0);
            }
            else if (Last >= Days[HighestIndex].Price * 0.998)
            {
                yield return new PriceFinding("HighestNow", 58 + Math.Min(30, height / 4), LowestIndex, LastIndex, 0);
            }
        }

        // How many times the price of its best and its worst day.
        var top = LastPlaceOf(highest);
        var bottom = LastPlaceOf(lowest);
        if (Last < highest && LastIndex - top >= DaysOfWeek)
        {
            yield return new PriceFinding("DownSince", Strength(highest / Last), top, LastIndex, Last / highest);
        }

        if (Last > lowest && LastIndex - bottom >= DaysOfWeek)
        {
            yield return new PriceFinding("UpSince", Strength(Last / lowest), bottom, LastIndex, Last / lowest);
        }

        foreach (var finding in Jumps(options).Concat(RoundTrips(options)))
        {
            yield return finding;
        }

        var weeks = WeeksInARow();
        if (Math.Abs(weeks) >= options.FewestWeeksInARow)
        {
            yield return new PriceFinding(weeks > 0 ? "WeeksUp" : "WeeksDown", 40 + 4 * Math.Abs(weeks), LastIndex - Math.Abs(weeks) * DaysOfWeek, LastIndex, Math.Abs(weeks));
        }
    }

    /// <summary>The largest move of a single day that stayed: a day later the price had not gone back.</summary>
    private IEnumerable<PriceFinding> Jumps(ItemAnalyticsOptions options)
    {
        var jump = Changes
            .Where(change => change.Days == 1 && change.Index >= 3 && change.Index <= LastIndex - 2)
            .Select(change => (Change: change, Kept: Kept(change)))
            .Where(candidate => candidate.Kept)
            .Select(candidate => candidate.Change)
            .MaxBy(change => Math.Abs(Math.Log(1 + change.Percent / 100)));
        if (jump is null || Math.Abs(jump.Percent) < options.JumpPercent)
        {
            yield break;
        }

        // On an item that jumps every week one more jump is no news.
        var usual = Median(Changes.Select(change => Math.Abs(change.Percent)));
        var rarity = Math.Min(1, Math.Abs(jump.Percent) / Math.Max(0.5, usual * 8));
        yield return new PriceFinding(jump.Percent > 0 ? "JumpedInADay" : "FellInADay", (8 + Strength(1 + Math.Abs(jump.Percent) / 100)) * rarity, jump.Index - 1, jump.Index, Math.Abs(jump.Percent));

        bool Kept(DayChange change)
        {
            var before = Median(Days.Skip(change.Index - 3).Take(3).Select(day => day.Price));
            var after = Median(Days.Skip(change.Index).Take(3).Select(day => day.Price));
            var move = Days[change.Index].Price - Days[change.Index - 1].Price;
            return Math.Sign(after - before) == Math.Sign(move) && Math.Abs(after - before) >= Math.Abs(move) * 0.6;
        }
    }

    /// <summary>A fall that was made good again, or a rise that was lost again.</summary>
    private IEnumerable<PriceFinding> RoundTrips(ItemAnalyticsOptions options)
    {
        foreach (var isFall in new[] { true, false })
        {
            PriceFinding? best = null;
            var start = 0;
            for (var index = 1; index <= LastIndex; index++)
            {
                var isBack = isFall ? Calm[index] >= Calm[start] : Calm[index] <= Calm[start];
                if (!isBack)
                {
                    continue;
                }

                if (index - start is > 3 and <= LongestRoundTripDays)
                {
                    var between = Calm.Skip(start).Take(index - start + 1).ToList();
                    var turn = isFall ? between.Min() : between.Max();
                    var size = Math.Abs(turn / Calm[start] - 1) * 100;
                    var score = 24 + Math.Min(60, size * (isFall ? 1.1 : 0.55));
                    if (size >= options.RoundTripPercent && (best is null || score > best.Score))
                    {
                        best = new PriceFinding(isFall ? "FellAndCameBack" : "RoseAndLostIt", score, start, index, size);
                    }
                }

                start = index;
            }

            if (best is not null)
            {
                yield return best;
            }
        }
    }

    /// <summary>From 0 for no change to 75 for twice the price and 95 at most.</summary>
    private static double Strength(double times) => Math.Min(95, 20 + 55 * Math.Log2(Math.Max(1, times)));

    private int LastPlaceOf(double price) => Enumerable.Range(0, Calm.Count).Last(index => Math.Abs(Calm[index] - price) < Nothing * price);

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
