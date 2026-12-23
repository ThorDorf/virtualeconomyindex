using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Play.OnePriceIsALie;

/// <summary>The <c>OnePriceIsALie</c> configuration section (<c>Configuration/Web.OnePriceIsALie.json</c>).</summary>
public sealed class OnePriceIsALieOptions
{
    public const string SectionName = "OnePriceIsALie";

    /// <summary>The games whose items are asked, by slug. Every question has an item of as many of them as it has places.</summary>
    [Required]
    public Dictionary<string, OnePriceIsALieGameOptions> Games { get; } = new(StringComparer.Ordinal);

    /// <summary>The number of items of each game whose sales are looked at, those with the highest value for sale first.</summary>
    [Range(20, 2000)]
    public int MaximumItemsPerGame { get; set; } = 600;

    /// <summary>The number of items of each game to choose from: those that players spent the most on, so that they are known.</summary>
    [Range(20, 1000)]
    public int KnownItemsPerGame { get; set; } = 70;

    /// <summary>The longest name that still stands on a quarter of a phone.</summary>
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

    /// <summary>The number of items of a question.</summary>
    [Range(2, 6)]
    public int ChoiceCount { get; set; } = 4;

    /// <summary>The number of rounds of a day. No item comes twice in them.</summary>
    [Range(1, 20)]
    public int RoundsPerDay { get; set; } = 3;

    /// <summary>How many times too high or too low the lie of the first question is.</summary>
    [Range(1.5, 100)]
    public decimal FirstLieFactor { get; set; } = 9m;

    /// <summary>The same for the last question, which is the hardest.</summary>
    [Range(1.5, 100)]
    public decimal LastLieFactor { get; set; } = 3m;

    /// <summary>How many lies of a round may be about items of one game, or the name of the game would be a hint.</summary>
    [Range(1, 20)]
    public int MaximumLiesPerGame { get; set; } = 3;

    /// <summary>The number of votes of a question from which their shares are shown.</summary>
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
public sealed class OnePriceIsALieGameOptions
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
