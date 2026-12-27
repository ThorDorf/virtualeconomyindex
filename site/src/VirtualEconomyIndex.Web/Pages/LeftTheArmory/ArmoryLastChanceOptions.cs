using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.LeftTheArmory;

/// <summary>The <c>ArmoryLastChance</c> configuration section (<c>Configuration/Web.ArmoryLastChance.json</c>): what Valve marked as last chance.</summary>
public sealed class ArmoryLastChanceOptions
{
    public const string SectionName = "ArmoryLastChance";

    /// <summary>Off when these items are counted among those that left.</summary>
    public bool Enabled { get; set; }

    [Required]
    public string GameSlug { get; set; } = string.Empty;

    /// <summary>The day of Valve's announcement.</summary>
    public DateOnly AnnouncedOn { get; set; }

    /// <summary>The day whose closing prices are compared with now: the first whole day with prices of our own for the stickers and charms too.</summary>
    public DateOnly PriceBefore { get; set; }

    /// <summary>The collections of the game with the mark; Valve named none, the list is from pictures of the game.</summary>
    public IList<string> CollectionSlugs { get; } = [];

    public IList<string> CaseSlugs { get; } = [];

    /// <summary>A change is only shown for a collection with both prices for at least this share of its items.</summary>
    [Range(0.1, 1)]
    public double MinimumItemsShare { get; set; } = 0.8;

    /// <summary>How many of the items that moved most in 24 hours are shown.</summary>
    [Range(0, 24)]
    public int MoverCount { get; set; } = 6;

    /// <summary>Cheaper items jump by whole cents.</summary>
    [Range(0, 1000)]
    public decimal MoverMinimumPrice { get; set; } = 0.5m;

    [Range(1, 20)]
    public int MoverMinimumMarketplaces { get; set; } = 3;

    [Range(0, 1000)]
    public decimal MoverMinimumChangePercent { get; set; } = 5;
}
