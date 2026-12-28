using System.Globalization;
using VirtualEconomyIndex.Web.Components.Stage;

namespace VirtualEconomyIndex.Web.Components.StageGraph;

/// <summary>The round prices beside a graph and the dates below it. Pure; no ASP.NET Core types.</summary>
public static class StageGraphScale
{
    private const int MostPriceSteps = 4;
    private const int MostDates = 5;
    private const decimal CopperPerGold = 10_000m;

    /// <summary>From this many days on the first days of months are named in place of days.</summary>
    private const int FewestDaysForMonths = 45;

    private static readonly decimal[] RoundSteps = [1m, 2m, 2.5m, 5m, 10m];

    private static readonly (decimal Size, string Letter)[] Sizes = [(1_000_000_000m, "B"), (1_000_000m, "M"), (1_000m, "K")];

    /// <summary>The round prices from <paramref name="lowest"/> to <paramref name="highest"/>, lowest first.</summary>
    public static IReadOnlyList<decimal> Prices(decimal lowest, decimal highest)
    {
        if (highest <= lowest)
        {
            return [];
        }

        var smallestStep = (highest - lowest) / MostPriceSteps;
        var size = 1m;
        while (size > smallestStep)
        {
            size /= 10m;
        }

        while (size * 10m <= smallestStep)
        {
            size *= 10m;
        }

        var step = RoundSteps.Select(round => round * size).First(candidate => candidate >= smallestStep);
        var prices = new List<decimal>();
        for (var price = Math.Ceiling(lowest / step) * step; price <= highest; price += step)
        {
            prices.Add(price);
        }

        return prices;
    }

    /// <summary>A round price in as few characters as it needs: "$1,250", "1.5B", "12g". The unit of a game stands beside the large price.</summary>
    public static string PriceText(decimal price, StageNumberFormat format)
    {
        ArgumentNullException.ThrowIfNull(format);
        if (format.IsCopper)
        {
            return price >= CopperPerGold ? Number(price / CopperPerGold) + "g" : price >= 100m ? Number(price / 100m) + "s" : Number(price) + "c";
        }

        // From ten thousand on, so that "1,250" stays whole.
        var (size, letter) = Math.Abs(price) < 10_000m ? (1m, string.Empty) : Sizes.First(candidate => Math.Abs(price) >= candidate.Size);
        return format.Prefix + Number(price / size) + letter;
    }

    /// <summary>The points of a series of days that carry a date: the first days of months, or days at even distances.</summary>
    public static IReadOnlyList<(int Index, string Text)> Dates(DateOnly firstDay, int count)
    {
        if (count < FewestDaysForMonths)
        {
            return Evenly(count, index => firstDay.AddDays(index).ToString("d MMM", CultureInfo.InvariantCulture));
        }

        var months = Enumerable.Range(0, count).Where(index => firstDay.AddDays(index).Day == 1).ToList();
        var step = (int)Math.Ceiling(months.Count / (double)MostDates);
        var format = count > 800 ? "yyyy" : "MMM";
        return [.. months.Where((_, position) => position % step == 0).Select(index => (index, firstDay.AddDays(index).ToString(format, CultureInfo.InvariantCulture)))];
    }

    /// <summary>The points of a series of hours that carry a time.</summary>
    public static IReadOnlyList<(int Index, string Text)> Hours(DateTime firstHourUtc, int count) =>
        Evenly(count, index => firstHourUtc.AddHours(index).ToString("HH:mm", CultureInfo.InvariantCulture));

    private static List<(int Index, string Text)> Evenly(int count, Func<int, string> textOf)
    {
        var step = Math.Max(1, (int)Math.Round((count - 1) / (double)(MostDates - 1)));
        return [.. Enumerable.Range(0, count).Where(index => index % step == 0).Select(index => (index, textOf(index)))];
    }

    private static string Number(decimal value) => value.ToString(Math.Abs(value) < 0.01m ? "0.####" : "#,0.##", CultureInfo.InvariantCulture);
}
