using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <summary>The <c>HigherOrLower</c> configuration section (<c>Configuration/Web.HigherOrLower.json</c>).</summary>
public sealed class HigherOrLowerOptions
{
    public const string SectionName = "HigherOrLower";

    /// <summary>The game that is played at <see cref="HigherOrLowerPaths.Default"/>; every other one has an address with its slug.</summary>
    [Required]
    public string GameSlug { get; set; } = "cs2";

    /// <summary>The games whose items are compared, by slug. A game is played once it is released.</summary>
    [Required]
    public Dictionary<string, HigherOrLowerGameOptions> Games { get; } = new(StringComparer.Ordinal);

    /// <summary>The number of questions of the daily round.</summary>
    [Range(1, 50)]
    public int DailyQuestionCount { get; set; } = 10;

    /// <summary>The highest number of questions of one free game, which ends at the first wrong answer.</summary>
    [Range(1, 200)]
    public int FreePlayQuestionCount { get; set; } = 50;

    /// <summary>How much dearer the dearer item of a pair must be than the cheaper one.</summary>
    [Range(1, 1000)]
    public decimal MinimumPriceDifferencePercent { get; set; } = 15m;

    /// <summary>The dearer item of a pair costs at most this many times the cheaper one, unless no such item is left.</summary>
    [Range(2, 1000000)]
    public decimal MaximumPriceRatio { get; set; } = 10m;

    /// <summary>The hour (Coordinated Universal Time) from which the prices of the day before are used; the daily rollup has finished them by then.</summary>
    [Range(0, 23)]
    public int NewPricesFromHourUtc { get; set; } = 3;

    /// <summary>The oldest prices a round may use, in days.</summary>
    [Range(1, 60)]
    public int MaximumPriceAgeDays { get; set; } = 14;
}
