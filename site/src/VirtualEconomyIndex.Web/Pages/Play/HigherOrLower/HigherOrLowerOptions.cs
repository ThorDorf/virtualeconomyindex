using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <summary>The <c>HigherOrLower</c> configuration section (<c>Configuration/Web.HigherOrLower.json</c>).</summary>
public sealed class HigherOrLowerOptions
{
    public const string SectionName = "HigherOrLower";

    /// <summary>The game whose items are compared.</summary>
    [Required]
    public string GameSlug { get; set; } = "cs2";

    /// <summary>The number of questions of the daily round.</summary>
    [Range(1, 50)]
    public int DailyQuestionCount { get; set; } = 10;

    /// <summary>The highest number of questions of one free game, which ends at the first wrong answer.</summary>
    [Range(1, 200)]
    public int FreePlayQuestionCount { get; set; } = 50;

    /// <summary>The lowest price of an item, in United States dollars.</summary>
    [Range(0.01, 1000000)]
    public decimal MinimumPrice { get; set; } = 1m;

    /// <summary>The lowest number of marketplaces behind a price.</summary>
    [Range(1, 100)]
    public int MinimumMarketplaceCount { get; set; } = 2;

    /// <summary>The lowest number of listed units behind a price.</summary>
    [Range(0, int.MaxValue)]
    public int MinimumQuantity { get; set; } = 20;

    /// <summary>The number of items the rounds are drawn from, highest listed value first.</summary>
    [Range(2, 5000)]
    public int MaximumItemCount { get; set; } = 400;

    /// <summary>
    /// While no finished day has enough prices, a round starts on the first hour of the day with this many items
    /// (<see cref="HigherOrLowerRoundReader.FirstRoundDate"/>).
    /// </summary>
    [Range(2, 5000)]
    public int FirstRoundMinimumItemCount { get; set; } = 100;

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
