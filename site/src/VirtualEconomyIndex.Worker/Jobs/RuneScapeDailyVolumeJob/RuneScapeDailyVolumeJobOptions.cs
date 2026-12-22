using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Worker.Jobs.RuneScape;

namespace VirtualEconomyIndex.Worker.Jobs.RuneScapeDailyVolumeJob;

/// <summary>The settings of <see cref="RuneScapeDailyVolumeJob"/> outside its schedule, from the section <c>DailyVolume:&lt;game&gt;</c> of each game in <see cref="RuneScapeGames"/>.</summary>
public sealed class RuneScapeDailyVolumeJobOptions
{
    public const string SectionName = "DailyVolume";

    /// <summary>The connector whose source tells the trades of the day.</summary>
    [Required]
    public string ConnectorName { get; set; } = string.Empty;

    /// <summary><c>marketplaces.slug</c> of the exchange.</summary>
    [Required]
    public string MarketplaceSlug { get; set; } = string.Empty;

    /// <summary>The <c>source_price_daily.source_name</c> the rows get; the index definition names it too.</summary>
    [Required]
    [StringLength(50)]
    public string SourceName { get; set; } = string.Empty;

    /// <summary>Only this many items, those with the highest traded value of the day.</summary>
    [Range(1, 10000)]
    public int MaximumItems { get; set; }

    /// <summary>The configuration section with the price list pages of the game, whose items are always included.</summary>
    [Required]
    public string ListedItemsSection { get; set; } = string.Empty;
}
