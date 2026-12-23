using System.Globalization;

namespace VirtualEconomyIndex.Web.Pages.PriceHistory;

/// <summary>How the price history pages print their numbers. The script <c>price-history</c> prints them the same way.</summary>
public static class PriceHistoryFormat
{
    private const int WeeksWithDay = 60;
    private const string Minus = "\u2212";

    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-US");

    /// <summary>"+278%", "−1.4%", and "×22" from a tenfold on, which nobody can picture in percent.</summary>
    public static string Change(double factor)
    {
        if (factor >= 10)
        {
            return "×" + factor.ToString("0", Culture);
        }

        var percent = (factor - 1) * 100;
        var size = Math.Abs(percent);
        var digits = size.ToString(size >= 10 ? "0" : "0.0", Culture);
        return digits is "0.0" ? "0%" : (percent < 0 ? Minus : "+") + digits + "%";
    }

    /// <summary>"716,810", "30.1M" and "1.39B".</summary>
    public static string Coins(double amount) => amount switch
    {
        >= 1e9 => (amount / 1e9).ToString("0.00", Culture) + "B",
        >= 1e6 => (amount / 1e6).ToString(amount >= 1e8 ? "0" : "0.0", Culture) + "M",
        _ => amount.ToString("N0", Culture),
    };

    /// <summary>The number of bonds an item costs, or below a tenth of one the number of items a bond buys.</summary>
    public static (string Number, bool IsPerBond) Bonds(double bonds) => bonds < 0.1
        ? ((1 / bonds).ToString("N0", Culture), true)
        : (bonds.ToString(bonds >= 100 ? "N0" : bonds >= 1 ? "0.0" : "0.00", Culture), false);

    public static string Count(long count) => count >= 1_000_000 ? Coins(count) : count.ToString("N0", Culture);

    public static string Month(int week) => PriceWeek.LastDay(week).ToString("MMMM yyyy", Culture);

    /// <summary>The start of a period: the day when it is at most about a year ago, else the month.</summary>
    public static string Start(int week, int lastWeek) => lastWeek - week <= WeeksWithDay ? Day(PriceWeek.LastDay(week)) : Month(week);

    public static string Day(DateOnly day) => day.ToString("d MMMM yyyy", Culture);
}
