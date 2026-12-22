using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob;

/// <summary>
/// The keys of the section <c>IndexationGate</c> that <see cref="IndexStateEvaluationJob"/> reads (architecture section 8).
/// The keys of the same section that the web application's indexation features read live in their own fragment.
/// </summary>
public sealed class IndexStateEvaluationJobOptions
{
    public const string SectionName = "IndexationGate";

    /// <summary><c>IndexationGate:Paused</c>: freezes releases. While true, no page becomes <c>Indexable</c> that is not already.</summary>
    public bool Paused { get; set; }

    /// <summary><c>IndexationGate:Rules</c>: the thresholds of the data-quality rule of each page type.</summary>
    [Required]
    public IndexationGateRules Rules { get; set; } = new();

    /// <summary><c>IndexationGate:MaximumHistoryGapDays</c>: days of history may miss this many days (default 2, product specification section 2.7).</summary>
    [Range(0, 365)]
    public int MaximumHistoryGapDays { get; set; } = 2;

    /// <summary>
    /// <c>IndexationGate:ReleaseHistoryExceptionDays</c>: for this many days after a release, "days of history" means every day
    /// since the release (default 30, SEO-2).
    /// </summary>
    [Range(0, 365)]
    public int ReleaseHistoryExceptionDays { get; set; } = 30;

    /// <summary>
    /// <c>IndexationGate:MaximumEntityCacheTags</c>: when one batch changes the state of more item pages than this, the job writes
    /// the game's price tag instead of one tag per item, so the cache invalidation table does not receive a row per page
    /// (default 100).
    /// </summary>
    [Range(1, 100000)]
    public int MaximumEntityCacheTags { get; set; } = 100;

    /// <summary><c>IndexationGate:WriteBatchSize</c>: entities or page rows per batch, and rows per statement (default 1000, TECH-3).</summary>
    [Range(1, 1000)]
    public int WriteBatchSize { get; set; } = 1000;
}

/// <summary><c>IndexationGate:Rules</c>.</summary>
public sealed class IndexationGateRules
{
    [Required]
    public MarketplaceHistoryRule Item { get; set; } = new();

    [Required]
    public VariantRule Variant { get; set; } = new();

    [Required]
    public ContainerRule Container { get; set; } = new();

    [Required]
    public ItemListRule ItemList { get; set; } = new();

    [Required]
    public CollectionRule Collection { get; set; } = new();

    [Required]
    public MarketplaceRule Marketplace { get; set; } = new();

    [Required]
    public MarketplaceComparisonRule MarketplaceComparison { get; set; } = new();

    [Required]
    public IndexRule Index { get; set; } = new();

    [Required]
    public MoversRule Movers { get; set; } = new();
}

/// <summary>Marketplaces with a current price and days of history (PROD-5).</summary>
public class MarketplaceHistoryRule
{
    [Range(1, 100)]
    public int MinimumMarketplaces { get; set; } = 3;

    [Range(1, 3650)]
    public int MinimumHistoryDays { get; set; } = 30;
}

/// <summary><c>IndexationGate:Rules:Variant</c>.</summary>
public sealed class VariantRule : MarketplaceHistoryRule
{
    [Range(0, 100)]
    public int MinimumLiquidityScore { get; set; } = 25;
}

/// <summary><c>IndexationGate:Rules:Container</c>.</summary>
public sealed class ContainerRule : MarketplaceHistoryRule
{
    [Range(0, 100)]
    public int MinimumPricedContentPercent { get; set; } = 90;
}

/// <summary><c>IndexationGate:Rules:ItemList</c>.</summary>
public sealed class ItemListRule
{
    /// <summary>Passing items a top-level category needs (default 10).</summary>
    [Range(1, 100000)]
    public int MinimumItemsCategory { get; set; } = 10;

    /// <summary>Passing items a weapon list (second level) needs (default 5).</summary>
    [Range(1, 100000)]
    public int MinimumItemsWeapon { get; set; } = 5;
}

/// <summary><c>IndexationGate:Rules:Collection</c>.</summary>
public sealed class CollectionRule
{
    [Range(0, 100)]
    public int MinimumPassingItemPercent { get; set; } = 70;
}

/// <summary><c>IndexationGate:Rules:Marketplace</c>.</summary>
public sealed class MarketplaceRule
{
    /// <summary>Items with a current price a profile needs (default 500).</summary>
    [Range(1, 1000000)]
    public int MinimumPricedItems { get; set; } = 500;

    /// <summary>The fees were checked against their source at most this many days ago (default 90).</summary>
    [Range(1, 3650)]
    public int MaximumFeeAgeDays { get; set; } = 90;
}

/// <summary><c>IndexationGate:Rules:MarketplaceComparison</c>.</summary>
public sealed class MarketplaceComparisonRule
{
    /// <summary>Items with a current price on both marketplaces a comparison needs (default 100).</summary>
    [Range(1, 1000000)]
    public int MinimumSharedItems { get; set; } = 100;

    /// <summary>The slugs of the marketplaces whose comparisons with each other may be indexed; none by default.</summary>
    [Required]
    public IReadOnlyList<string> Marketplaces { get; set; } = [];
}

/// <summary><c>IndexationGate:Rules:Index</c>.</summary>
public sealed class IndexRule
{
    [Range(1, 3650)]
    public int MinimumDailyCloses { get; set; } = 30;
}

/// <summary><c>IndexationGate:Rules:Movers</c>.</summary>
public sealed class MoversRule
{
    [Range(1, 1000)]
    public int MinimumRows { get; set; } = 20;
}

/// <summary>
/// The thresholds of other sections that the job reads: <c>Freshness:StaleAfterMinutes</c> (360), <c>LinkGraph:MinimumInboundLinks</c>
/// (5), <c>Pruning:FailedDataQualityDays</c> (14) and <c>IndexationGate:FirstInboundLinkCohort</c> (2: the pages of cohort 1 do not
/// wait for the crawl that counts inbound links). Built from configuration by the service collection extension.
/// </summary>
public sealed record IndexStateEvaluationSharedThresholds(int StaleAfterMinutes, int MinimumInboundLinks, int FailedDataQualityDays, int FirstInboundLinkCohort);
