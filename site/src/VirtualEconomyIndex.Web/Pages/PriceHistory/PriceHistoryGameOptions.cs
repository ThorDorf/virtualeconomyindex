using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.PriceHistory;

/// <summary>What the price history pages of one game show, and how they measure it.</summary>
public sealed class PriceHistoryGameOptions
{
    /// <summary>The connector whose source publishes the guide prices.</summary>
    [Required]
    public string ConnectorName { get; set; } = string.Empty;

    /// <summary>The item everything can be counted in: a bond, which players buy with real money.</summary>
    [Required]
    public string BondName { get; set; } = string.Empty;

    /// <summary>The first day shown: when the first bond price had settled.</summary>
    [Required]
    public DateOnly FirstDay { get; set; }

    /// <summary>
    /// The first day the source knows the trades of. An item that appeared after it has a guide price before anyone could trade it,
    /// so its history begins with its first trade.
    /// </summary>
    [Required]
    public DateOnly FirstVolumeDay { get; set; }

    /// <summary>The first weeks of a new item that are left out: its guide price starts at a guess and needs time to reach the trades.</summary>
    [Range(0, 52)]
    public int SettlingWeeks { get; set; }

    /// <summary>
    /// The game lets a guide price move only so far in a day, so that of a new item runs after the trades for weeks. Its history begins
    /// with the first <see cref="SettledWeeks"/> weeks in a row that each moved less than this, or after
    /// <see cref="MaximumSettlingWeeks"/> weeks at the latest.
    /// </summary>
    [Range(1, 100)]
    public decimal SettledMovePercent { get; set; }

    [Range(1, 26)]
    public int SettledWeeks { get; set; }

    [Range(0, 104)]
    public int MaximumSettlingWeeks { get; set; }

    /// <summary>An item with a shorter history is not shown.</summary>
    [Range(2, 520)]
    public int MinimumWeeks { get; set; }

    /// <summary>Whole histories requested in one run.</summary>
    [Range(1, 50)]
    public int ItemsPerRun { get; set; }

    /// <summary>A whole history is requested again after this many days, for its trades; the prices in between come from one request for all items.</summary>
    [Range(1, 90)]
    public int RefreshDays { get; set; }

    [Range(1, 200)]
    public int LatestPerRequest { get; set; }

    [Range(1, 168)]
    public int LatestIntervalHours { get; set; }

    /// <summary>The weeks over which a normal weekly move is measured.</summary>
    [Range(4, 520)]
    public int SwingWeeks { get; set; }

    /// <summary>The weeks over which two items are compared.</summary>
    [Range(8, 520)]
    public int CompanionWeeks { get; set; }

    /// <summary>The fewest weeks in which both items moved.</summary>
    [Range(8, 520)]
    public int MinimumCompanionWeeks { get; set; }

    /// <summary>Two items moved together when they went the same way in at least this share of the weeks. Chance alone gives about 50.</summary>
    [Range(50, 100)]
    public int MinimumSameDirectionPercent { get; set; }

    [Range(0, 1)]
    public double MinimumCompanionCorrelation { get; set; }

    [Range(1, 6)]
    public int CompanionCount { get; set; }

    /// <summary>The change beside a game update is that from the week before it to this many weeks later.</summary>
    [Range(1, 26)]
    public int UpdateEffectWeeks { get; set; }

    [Range(1, 20)]
    public int UpdateCount { get; set; }

    /// <summary>The items of the same group an item page leads on to, those with the most coins traded first.</summary>
    [Range(1, 60)]
    public int OtherItemCount { get; set; }

    [Required]
    [Url]
    public string SourceUrl { get; set; } = string.Empty;

    /// <summary>The colour of the pages that show no single item.</summary>
    [Range(0, 11)]
    public int Tint { get; set; }

    [MinLength(1)]
    public List<PriceHistoryGroupOptions> Groups { get; } = [];

    public List<PriceHistoryUpdateOptions> Updates { get; } = [];

    /// <summary>The bond and the items of every group.</summary>
    public IEnumerable<string> ItemNames => Groups.SelectMany(group => group.Items).Prepend(BondName).Distinct(StringComparer.Ordinal);
}
