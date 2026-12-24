namespace VirtualEconomyIndex.Web.Pages.PriceHistory;

/// <summary>
/// The weeks of the price history, numbered from 1970. A week runs from Wednesday to Tuesday: the game is updated on Wednesdays, so
/// the price of a week, that of its last day, is the last one before the next update.
/// </summary>
public static class PriceWeek
{
    private const int DaysPerWeek = 7;

    private static readonly int Epoch = new DateOnly(1970, 1, 1).DayNumber;

    public static int Of(DateOnly day) => (day.DayNumber - Epoch + 1) / DaysPerWeek;

    /// <summary>The Tuesday the week ends with.</summary>
    public static DateOnly LastDay(int week) => DateOnly.FromDayNumber(Epoch + (week * DaysPerWeek) + 5);
}
