using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.MoversJob;

/// <summary><c>Movers:Games:{gameSlug}:SteadyPrices</c>: how long the price must hold at both ends of a window.</summary>
public sealed record MoversSteadyPriceOptions
{
    /// <summary>The hours that count as "now".</summary>
    [Range(1, 24)]
    public int RecentHours { get; set; } = 3;

    /// <summary>The hours on both sides of the start of the 24 hour window.</summary>
    [Range(1, 12)]
    public int HoursAroundDayStart { get; set; } = 6;

    /// <summary>
    /// The days before the 24 hour window whose median close must lie on the side a move started from: an odd price that stood for a
    /// day and then ended is no move. Odd, so that one odd day never decides.
    /// </summary>
    [Range(1, 14)]
    public int DaysBeforeDayStart { get; set; } = 3;

    /// <summary>The days on both sides of the start of the 7 and 30 day windows.</summary>
    [Range(0, 3)]
    public int DaysAroundOlderStarts { get; set; } = 1;

    /// <summary>
    /// A change of more than this percentage counts only when the highest buy order has made at least half of it, so an item without buy
    /// orders is left out. Null where the source gives no buy orders.
    /// </summary>
    [Range(0, 1000)]
    public int? ConfirmedByBuyOrdersAbovePercent { get; set; }
}
