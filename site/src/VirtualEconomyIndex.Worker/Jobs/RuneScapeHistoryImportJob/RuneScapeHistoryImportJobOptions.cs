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

    /// <summary>The configuration section with the price list pages of the game, whose items are always included.</summary>
    [Required]
    public string ListedItemsSection { get; set; } = string.Empty;
}
