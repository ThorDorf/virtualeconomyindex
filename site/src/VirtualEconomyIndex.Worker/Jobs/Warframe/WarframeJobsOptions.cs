using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.Warframe;

/// <summary>The settings of the three jobs of Warframe outside their schedules, from the section <c>Warframe</c>.</summary>
public sealed class WarframeJobsOptions
{
    public const string SectionName = "Warframe";

    /// <summary><c>games.slug</c> of the game.</summary>
    [Required]
    public string GameSlug { get; set; } = string.Empty;

    /// <summary><c>item_classes.class_key</c> of the items in that game.</summary>
    [Required]
    public string ItemClassKey { get; set; } = string.Empty;

    /// <summary><c>marketplaces.slug</c> of warframe.market.</summary>
    [Required]
    public string MarketplaceSlug { get; set; } = string.Empty;

    /// <summary>Only this many items, those with the highest traded value of the last published day.</summary>
    [Range(1, 10000)]
    public int MaximumItems { get; set; }

    /// <summary>A shorter item list than this is taken for a broken response: nothing is written.</summary>
    [Range(1, 10000)]
    public int MinimumItems { get; set; }

    /// <summary>Items written per transaction (at most 1,000, TECH-3).</summary>
    [Range(1, 1000)]
    public int BatchSize { get; set; }

    /// <summary><c>source_price_daily.source_name</c> of the days before an item joined the catalogue, which <c>HistoryBackcast:SourcePriority</c> names.</summary>
    [Required]
    [StringLength(32)]
    public string SourceName { get; set; } = string.Empty;

    /// <summary>The source name of the days after that, which the backcast does not read, because the site then has its own closes.</summary>
    [Required]
    [StringLength(32)]
    public string LaterDaysSourceName { get; set; } = string.Empty;

    /// <summary>Days of history read at the first import.</summary>
    [Range(1, 3650)]
    public int MaximumDays { get; set; }

    /// <summary>Days read again when items have joined the catalogue, so that a new item gets a line at once.</summary>
    [Range(1, 3650)]
    public int DaysForNewItems { get; set; }

    /// <summary>A step starts no new request after this many seconds, so that other jobs of the call get their turn.</summary>
    [Range(1, 200)]
    public int SecondsPerStep { get; set; }
}
