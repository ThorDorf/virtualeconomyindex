using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Play.TradeOffer;

/// <summary>The <c>TradeOffer</c> configuration section (<c>Configuration/Web.TradeOffer.json</c>).</summary>
public sealed class TradeOfferOptions
{
    public const string SectionName = "TradeOffer";

    /// <summary>The games whose items are asked, by slug. All of them are traded on Steam, so their items can stand in one offer.</summary>
    [Required]
    public Dictionary<string, TradeOfferGameOptions> Games { get; } = new(StringComparer.Ordinal);

    /// <summary>The number of items of each game whose sales are looked at, those with the highest value for sale first.</summary>
    [Range(20, 2000)]
    public int MaximumItemsPerGame { get; set; } = 600;

    /// <summary>The number of items of each game to choose from: those that players spent the most on, so that they are known.</summary>
    [Range(20, 1000)]
    public int KnownItemsPerGame { get; set; } = 120;

    /// <summary>The longest name that still stands on a third of a phone.</summary>
    [Range(10, 200)]
    public int MaximumNameLength { get; set; } = 34;

    /// <summary>How old a true price may be when the round is drawn.</summary>
    [Range(1, 720)]
    public int MaximumPriceAgeHours { get; set; } = 24;

    /// <summary>The number of days whose sales say what an item is worth and how well it is known.</summary>
    [Range(1, 90)]
    public int SaleDayCount { get; set; } = 45;

    /// <summary>How many times higher or lower than its average sale a price may be. A price further off is a wish, not true.</summary>
    [Range(1.01, 10)]
    public decimal MaximumDistanceFromSales { get; set; } = 1.5m;

    [Range(1, 20)]
    public int QuestionCount { get; set; } = 10;

    /// <summary>The most items on the side with several of them; the other side always has one.</summary>
    [Range(2, 3)]
    public int MaximumItemsPerSide { get; set; } = 3;

    /// <summary>The number of rounds of a day. No item comes twice in them.</summary>
    [Range(1, 20)]
    public int RoundsPerDay { get; set; } = 3;

    /// <summary>The lowest price of the item that stands alone.</summary>
    [Range(1, 100000)]
    public decimal MinimumSinglePrice { get; set; } = 20m;

    /// <summary>The smallest part of the value of its side that an item must have, so that every item counts.</summary>
    [Range(0.01, 0.4)]
    public decimal MinimumShareOfSide { get; set; } = 0.12m;

    /// <summary>How many times more one side of the first offer is worth than the other.</summary>
    [Range(1.05, 10)]
    public decimal FirstValueRatio { get; set; } = 1.9m;

    /// <summary>The same for the last offer, which is the hardest.</summary>
    [Range(1.05, 10)]
    public decimal LastValueRatio { get; set; } = 1.2m;

    /// <summary>How far the ratio of an offer may be from the one aimed at, in percent.</summary>
    [Range(0.1, 20)]
    public decimal RatioTolerancePercent { get; set; } = 5m;

    /// <summary>How many offers of a round may have the same answer, and how many may have the lone item worth more.</summary>
    [Range(1, 20)]
    public int MaximumSameAnswers { get; set; } = 6;

    /// <summary>The number of votes of an offer from which their shares are shown.</summary>
    [Range(1, int.MaxValue)]
    public int MinimumVoteCount { get; set; } = 20;

    /// <summary>The hour (Coordinated Universal Time) at which the rounds of the day start.</summary>
    [Range(0, 23)]
    public int NewRoundsFromHourUtc { get; set; } = 3;

    /// <summary>How many rounds a visitor can play one after the other before "Ten more" ends.</summary>
    [Range(1, 1000)]
    public int MaximumRoundCount { get; set; } = 60;
}

/// <summary>Which items of one game are asked.</summary>
public sealed class TradeOfferGameOptions
{
    /// <summary>The source of the sales in <c>source_price_daily</c>.</summary>
    [Required]
    public string SaleSourceName { get; set; } = string.Empty;

    /// <summary>In the currency of the game.</summary>
    [Range(0.01, double.MaxValue)]
    public decimal MinimumPrice { get; set; } = 2m;

    [Range(1, 100)]
    public int MinimumMarketplaceCount { get; set; } = 1;
}
