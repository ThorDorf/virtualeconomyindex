using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Play.ThisOrThat;

/// <summary>The <c>ThisOrThat</c> configuration section (<c>Configuration/Web.ThisOrThat.json</c>).</summary>
public sealed class ThisOrThatOptions
{
    public const string SectionName = "ThisOrThat";

    /// <summary>The games whose items are paired, by slug. All of them are sold on the marketplace of <see cref="SaleSourceName"/>.</summary>
    [Required]
    public Dictionary<string, ThisOrThatGameOptions> Games { get; } = new(StringComparer.Ordinal);

    /// <summary>The number of items of each game to choose from, those with the highest value for sale first.</summary>
    [Range(20, 1000)]
    public int MaximumItemsPerGame { get; set; } = 500;

    [Range(1, 20)]
    public int QuestionCount { get; set; } = 10;

    /// <summary>The number of rounds of a day. No item comes twice in them.</summary>
    [Range(1, 20)]
    public int RoundsPerDay { get; set; } = 3;

    /// <summary>How many times dearer one item of a pair may be than the other.</summary>
    [Range(1.001, 2)]
    public decimal MaximumPriceRatio { get; set; } = 1.06m;

    /// <summary>How many times more often one item of a pair must be sold than the other, so that the answer is clear.</summary>
    [Range(1.01, 100)]
    public decimal MinimumSaleCountRatio { get; set; } = 1.3m;

    /// <summary>How many times more often it may be sold at most, so that the answer is not obvious.</summary>
    [Range(1.1, 100000)]
    public decimal MaximumSaleCountRatio { get; set; } = 12m;

    /// <summary>The source of the sales in <c>source_price_daily</c>. The texts of the page name its marketplace.</summary>
    [Required]
    public string SaleSourceName { get; set; } = "SteamListingHistory";

    /// <summary>The number of days whose sales are added up.</summary>
    [Range(1, 90)]
    public int SaleDayCount { get; set; } = 30;

    [Range(1, int.MaxValue)]
    public int MinimumSaleCount { get; set; } = 10;

    /// <summary>The oldest last day of the counted sales.</summary>
    [Range(1, 90)]
    public int MaximumSaleAgeDays { get; set; } = 45;

    /// <summary>The number of items of every game whose sales must be known up to the last counted day.</summary>
    [Range(1, 1000)]
    public int MinimumItemsWithSales { get; set; } = 40;

    /// <summary>The number of votes of a pair from which their shares are shown.</summary>
    [Range(1, int.MaxValue)]
    public int MinimumVoteCount { get; set; } = 20;

    /// <summary>The hour (Coordinated Universal Time) at which the rounds of the day start.</summary>
    [Range(0, 23)]
    public int NewRoundsFromHourUtc { get; set; } = 3;

    /// <summary>How many rounds a visitor can play one after the other before "Ten more" ends.</summary>
    [Range(1, 1000)]
    public int MaximumRoundCount { get; set; } = 60;
}

/// <summary>Which items of one game are paired.</summary>
public sealed class ThisOrThatGameOptions
{
    [Range(0.01, double.MaxValue)]
    public decimal MinimumPrice { get; set; } = 5m;

    [Range(1, 100)]
    public int MinimumMarketplaceCount { get; set; } = 1;
}
