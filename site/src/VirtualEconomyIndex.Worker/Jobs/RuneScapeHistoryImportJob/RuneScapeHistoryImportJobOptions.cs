using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Worker.Jobs.RuneScape;

namespace VirtualEconomyIndex.Worker.Jobs.RuneScapeHistoryImportJob;

/// <summary>The settings of <see cref="RuneScapeHistoryImportJob"/> outside its schedule, from the section <c>HistoryImport:&lt;game&gt;</c> of each game in <see cref="RuneScapeGames"/>.</summary>
public sealed class RuneScapeHistoryImportJobOptions
{
    public const string SectionName = "HistoryImport";

    /// <summary>The connector whose source lists the items of the game.</summary>
    [Required]
    public string ConnectorName { get; set; } = string.Empty;

    /// <summary><c>marketplaces.slug</c> of the exchange whose item identifiers the source takes.</summary>
    [Required]
    public string MarketplaceSlug { get; set; } = string.Empty;

    /// <summary>Only this many items, those with the highest traded value of the last 24 hours, get their published history.</summary>
    [Range(1, 10000)]
    public int MaximumItems { get; set; }

    /// <summary>Days of history kept; rarely traded items reach further back.</summary>
    [Range(1, 3650)]
    public int MaximumDays { get; set; }

    /// <summary>
    /// Whole days requested by one run, newest first, each with the prices of every item; the items follow once every day is there.
    /// 0 for a source that has no such request (<c>Connectors:&lt;name&gt;:DayTradesPath</c>).
    /// </summary>
    [Range(0, 100)]
    public int DaysPerRun { get; set; }

    /// <summary>Items requested by one run, one after another. <c>Connectors:RuneScapeWiki:RateLimit</c> must allow them.</summary>
    [Range(1, 100)]
    public int ItemsPerRun { get; set; }

    /// <summary>The pause between two requests. The source asks for no sustained load, and names no number.</summary>
    [Range(0, 60)]
    public int SecondsBetweenItems { get; set; }

    /// <summary>Raised when the import has learned to read more: every item that was imported before the first run with the new number is imported once more. 1 for none.</summary>
    [Range(1, 1000)]
    public int ImportVersion { get; set; } = 1;

    /// <summary>The guide price is only used when it is at most this far from the trades, on half of the days both have.</summary>
    [Range(0, 100)]
    public decimal MaximumGuideDeviationPercent { get; set; }

    /// <summary>It must change on at least this share of its days: that of a rare item stands still while the trades move.</summary>
    [Range(0, 100)]
    public int MinimumGuideChangedDaysPercent { get; set; }

    /// <summary>The fewest days with a guide price and a trade for the comparison.</summary>
    [Range(1, 365)]
    public int MinimumGuideOverlapDays { get; set; } = 1;

    /// <summary>The configuration section with the price list pages of the game, whose items are always included.</summary>
    [Required]
    public string ListedItemsSection { get; set; } = string.Empty;
}
