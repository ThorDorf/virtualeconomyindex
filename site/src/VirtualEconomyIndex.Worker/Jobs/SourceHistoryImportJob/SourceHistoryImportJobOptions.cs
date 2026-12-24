using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.SourceHistoryImportJob;

/// <summary>The <c>SourceHistoryImport</c> configuration section, with its defaults in <c>Configuration/Worker.SourceHistoryImportJob.json</c>.</summary>
public sealed class SourceHistoryImportJobOptions
{
    public const string SectionName = "SourceHistoryImport";

    /// <summary>
    /// The main game (<c>games.slug</c>). Every registered history client serves it; the other games of a source are listed in
    /// <c>Connectors:&lt;SourceName&gt;:Games</c> and share its rate limit.
    /// </summary>
    [Required]
    public string GameSlug { get; set; } = string.Empty;

    /// <summary>Hours between two imports of a source's window statistics.</summary>
    [Range(1, 720)]
    public int StatisticsRefreshHours { get; set; }

    /// <summary>A daily series imported less than this many days ago is not requested again.</summary>
    [Range(1, 365)]
    public int SeriesRefreshDays { get; set; }

    /// <summary>
    /// A finished walk over all variants starts again this many days after it started. It passes the recent series, so it only asks for
    /// those that are missing or old.
    /// </summary>
    [Range(1, 365)]
    public int WalkRestartDays { get; set; }

    /// <summary>The days of a daily series kept for an item's default variant, the one item and container pages show,
    /// and for the variants of an index, whose history starts where the shortest one does.</summary>
    [Range(1, 3650)]
    public int MaximumDays { get; set; }

    /// <summary>The days of a daily series kept for every other variant; fewer, because these are most of the rows.</summary>
    [Range(1, 3650)]
    public int MaximumDaysOfOtherVariants { get; set; }

    /// <summary>After this many requests in a row without a usable answer a source rests; the other sources go on.</summary>
    [Range(1, 100)]
    public int FailuresBeforePause { get; set; }

    /// <summary>How long such a source rests.</summary>
    [Range(1, 1440)]
    public int FailurePauseMinutes { get; set; }

    /// <summary>The most series one step requests, over all sources.</summary>
    [Range(1, 1000)]
    public int VariantsPerStep { get; set; }

    /// <summary>
    /// A default variant that this many marketplaces list comes before the variants of no cohort page: its item page then only
    /// waits for history. Keep it equal to <c>IndexationGate:Rules:Item:MinimumMarketplaces</c>.
    /// </summary>
    [Range(1, 50)]
    public int MinimumMarketplacesOfFirstVariants { get; set; }

    /// <summary>The most items of each other game whose daily series are imported: <see cref="MostListedItemsOfOtherGames"/>, then those sold most in the last 30 days.</summary>
    [Range(1, 100000)]
    public int MaximumItemsOfOtherGames { get; set; }

    /// <summary>The items of each other game with the most money listed come first: the market map shows them, and dear items sell too rarely to be among the most sold.</summary>
    [Range(0, 100000)]
    public int MostListedItemsOfOtherGames { get; set; }

    /// <summary>After this many requests for the main game a source spends one on another game. When the walk of the main game is complete, the others get every request.</summary>
    [Range(1, 1000)]
    public int MainGameRequestsPerOtherGameRequest { get; set; }
}
