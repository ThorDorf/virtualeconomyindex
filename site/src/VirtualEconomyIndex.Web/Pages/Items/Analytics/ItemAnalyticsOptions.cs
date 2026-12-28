using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Items.Analytics;

/// <summary>Settings of the page with every chart of an item (<c>ItemAnalytics</c>): when a chart has enough prices, and when something is worth a headline.</summary>
public sealed class ItemAnalyticsOptions
{
    public const string SectionName = "ItemAnalytics";

    /// <summary>The most days of prices the page reads (decision MON-1).</summary>
    [Range(30, 366)]
    public int MaximumDays { get; set; } = 365;

    /// <summary>Days on which our prices of whole games stood still. A price that only repeats that of the day before is not drawn as a price of such a day.</summary>
    public IReadOnlyList<DateOnly> UnreadDays { get; set; } = [];

    [Range(30, 365)]
    public int FewestDaysForWeekdays { get; set; } = 150;

    /// <summary>In this share of weeks the cheapest day must really have been cheaper than the dearest one.</summary>
    [Range(0.5, 1)]
    public double WeekdayAgreement { get; set; } = 0.66;

    [Range(0.05, 10)]
    public double WeekdayFewestPercent { get; set; } = 0.4;

    /// <summary>An item that stands still on more days than this share has no weekly pattern.</summary>
    [Range(0, 1)]
    public double StillShareLimit { get; set; } = 0.6;

    /// <summary>The calendar of days shows this many weeks, and needs this many days of changes.</summary>
    [Range(4, 53)]
    public int CalendarWeeks { get; set; } = 26;

    [Range(7, 365)]
    public int FewestDaysForCalendar { get; set; } = 28;

    /// <summary>A day in the calendar has its full colour from this change, in percent.</summary>
    [Range(0.1, 50)]
    public double CalendarFullColourPercent { get; set; } = 3;

    /// <summary>A day that moved less than this, in percent, was a calm day; the steps above it are the sizes of the days that were not.</summary>
    [Range(0.05, 10)]
    public double CalmPercent { get; set; } = 1;

    public IReadOnlyList<double> MoveSteps { get; set; } = [2, 5];

    /// <summary>Calm days are told from this share of all days on.</summary>
    [Range(0, 1)]
    public double CalmShareWorthTelling { get; set; } = 0.5;

    /// <summary>How many marketplaces, versions and items to compare with are shown.</summary>
    [Range(2, 20)]
    public int MostMarkets { get; set; } = 8;

    [Range(2, 20)]
    public int MostVersions { get; set; } = 10;

    [Range(2, 20)]
    public int MostPartners { get; set; } = 8;

    /// <summary>What the price buys is drawn piece by piece: from this many pieces to that many.</summary>
    [Range(2, 100)]
    public int FewestPieces { get; set; } = 4;

    [Range(10, 500)]
    public int MostPieces { get; set; } = 150;

    /// <summary>How far a whole number of pieces may be from the price, in percent.</summary>
    [Range(0.5, 20)]
    public double PieceDifferencePercent { get; set; } = 4;

    /// <summary>The path of the item players buy with real money in each game, which everyone knows the worth of.</summary>
    public Dictionary<string, string> MoneyItems { get; set; } = [];

    /// <summary>The address on every chart, so that a picture of it says where it is from.</summary>
    [Required]
    public string Address { get; set; } = "virtualeconomyindex.com";
}
