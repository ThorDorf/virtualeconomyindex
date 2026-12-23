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

    /// <summary>The days on both sides of the start of the 7 and 30 day windows.</summary>
    [Range(0, 3)]
    public int DaysAroundOlderStarts { get; set; } = 1;
}
