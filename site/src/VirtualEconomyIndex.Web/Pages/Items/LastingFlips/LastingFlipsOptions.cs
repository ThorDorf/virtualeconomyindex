using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Items.LastingFlips;

/// <summary>The <c>LastingFlips</c> configuration section: whether the profit of a flip held over the last 24 hours.</summary>
public sealed class LastingFlipsOptions
{
    public const string SectionName = "LastingFlips";

    /// <summary>By game slug, the games whose source publishes both prices by the hour. Their item pages never show a flip from the last two trades.</summary>
    public Dictionary<string, LastingFlipsGame> Games { get; } = new(StringComparer.Ordinal);

    /// <summary>An item with trades on both sides in fewer of the 24 hours says nothing about a flip.</summary>
    [Range(1, 24)]
    public int MinimumPricedHours { get; set; } = 12;

    /// <summary>The list holds items whose flip left a profit in at least this many of the 24 hours.</summary>
    [Range(1, 24)]
    public int MinimumProfitableHours { get; set; } = 20;

    /// <summary>The list holds items whose flip leaves at least this much in a typical hour. The source rounds its averages to whole coins, so one coin can be rounding.</summary>
    [Range(0, 1000000)]
    public decimal MinimumProfit { get; set; } = 3m;

    /// <summary>The list holds items of which this many buy limits were traded in the 24 hours, on the side with fewer trades. Six is one every four hours.</summary>
    [Range(0, 1000)]
    public decimal MinimumDailyBuyLimits { get; set; } = 6m;

    [Range(1, 100)]
    public int ListedCount { get; set; } = 20;

    /// <summary>How many of them the page of the game shows.</summary>
    [Range(1, 100)]
    public int ExcerptCount { get; set; } = 5;

    /// <summary>How long after the end of an hour the source has it.</summary>
    [Range(0, 3600)]
    public int PublishDelaySeconds { get; set; } = 90;

    /// <summary>The pause after a request that failed or brought nothing new.</summary>
    [Range(5, 3600)]
    public int RetrySeconds { get; set; } = 60;

    /// <summary>How long the first visitors after a start wait for the 24 hours; later ones never wait.</summary>
    [Range(0, 60)]
    public int FirstVisitWaitSeconds { get; set; } = 5;

    /// <summary>When the newest hour ended longer ago than this, nothing is shown.</summary>
    [Range(1, 24)]
    public int MaximumAgeHours { get; set; } = 3;
}

/// <summary>Where the hours of one game come from.</summary>
public sealed class LastingFlipsGame
{
    [Required]
    public string ConnectorName { get; set; } = string.Empty;

    /// <summary>The marketplace whose identifiers the source uses.</summary>
    [Required]
    public string MarketplaceSlug { get; set; } = string.Empty;

    /// <summary>The slugs of items that cannot be sold on as they were bought. A bond costs a tenth of its price to make tradeable again.</summary>
    public IList<string> LeftOutItems { get; } = [];
}
