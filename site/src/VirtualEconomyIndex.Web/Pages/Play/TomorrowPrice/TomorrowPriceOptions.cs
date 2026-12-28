using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Play.TomorrowPrice;

/// <summary>The <c>TomorrowPrice</c> configuration section (<c>Configuration/Web.TomorrowPrice.json</c>).</summary>
public sealed class TomorrowPriceOptions
{
    public const string SectionName = "TomorrowPrice";

    /// <summary>The days before the question over which the moves of an item are counted.</summary>
    [Range(1, 30)]
    public int MovementDays { get; set; } = 7;

    /// <summary>A smaller change from one day to the next is no move.</summary>
    [Range(0.01, 50)]
    public decimal MinimumMovePercent { get; set; } = 1m;

    /// <summary>An item with a larger change in one day is left out: its price is not steady enough for a fair question.</summary>
    [Range(1, 1000)]
    public decimal MaximumMovePercent { get; set; } = 25m;

    /// <summary>On the page of an item the question is asked when its price moved on at least this many of the days.</summary>
    [Range(1, 30)]
    public int MinimumMoveCountOfItem { get; set; } = 2;

    /// <summary>The question is drawn from this many items that moved on the most days.</summary>
    [Range(1, 400)]
    public int LiveliestItemCount { get; set; } = 30;

    /// <summary>When the next day has no price, the first price within this many days is the answer.</summary>
    [Range(1, 14)]
    public int MaximumDaysToAnswer { get; set; } = 7;

    /// <summary>The game whose item is asked for after a round with items of several games.</summary>
    [Required]
    public string DefaultGameSlug { get; set; } = "cs2";
}
