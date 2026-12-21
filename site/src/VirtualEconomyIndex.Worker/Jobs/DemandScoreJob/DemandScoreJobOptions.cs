using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace VirtualEconomyIndex.Worker.Jobs.DemandScoreJob;

/// <summary>The four weights of the demand score (search playbook section 2.4). They must add up to 1.</summary>
public sealed class DemandScoreWeights
{
    /// <summary><c>DemandScore:Weights:TradingVolume</c> (default 0.40).</summary>
    [Range(0, 1)]
    public decimal TradingVolume { get; set; } = 0.40m;

    /// <summary><c>DemandScore:Weights:ListingCount</c> (default 0.25).</summary>
    [Range(0, 1)]
    public decimal ListingCount { get; set; } = 0.25m;

    /// <summary><c>DemandScore:Weights:MedianPrice</c> (default 0.20).</summary>
    [Range(0, 1)]
    public decimal MedianPrice { get; set; } = 0.20m;

    /// <summary><c>DemandScore:Weights:Recency</c> (default 0.15).</summary>
    [Range(0, 1)]
    public decimal Recency { get; set; } = 0.15m;

    public decimal Sum => TradingVolume + ListingCount + MedianPrice + Recency;
}

/// <summary>
/// The section <c>DemandScore</c> that <see cref="DemandScoreJob"/> reads (architecture section 8). Validated at start: the weights
/// add up to 1, and the tiers name real page types and include the three scored ones.
/// </summary>
public sealed class DemandScoreJobOptions : IValidatableObject
{
    public const string SectionName = "DemandScore";

    /// <summary>The page types the job scores (<c>demand_score</c> is written for these only).</summary>
    public static readonly IReadOnlyList<string> ScoredPageTypes = ["Item", "Variant", "Container"];

    private static readonly HashSet<string> KnownPageTypes = new(StringComparer.Ordinal)
    {
        "Item", "Variant", "Container", "Collection", "ItemList", "Marketplace", "MarketplaceComparison", "Index", "Movers",
        "Statistics", "Update", "Content", "Tool", "Static",
    };

    /// <summary><c>DemandScore:Weights</c>.</summary>
    [Required]
    public DemandScoreWeights Weights { get; set; } = new();

    /// <summary><c>DemandScore:VolumeWindowDays</c>: days of the trading-volume proxy and of the median price (default 30).</summary>
    [Range(1, 365)]
    public int VolumeWindowDays { get; set; } = 30;

    /// <summary><c>DemandScore:RecencyDays</c>: an item released within this many days is recent (default 90).</summary>
    [Range(0, 3650)]
    public int RecencyDays { get; set; } = 90;

    /// <summary>
    /// <c>DemandScore:EntryTiers</c>: page type to tier (search playbook section 2.4: hubs, containers and collections before items).
    /// A page type without a tier keeps its <c>release_priority</c>.
    /// </summary>
    [Required]
    public Dictionary<string, int> EntryTiers { get; set; } = new(StringComparer.Ordinal)
    {
        ["ItemList"] = 9,
        ["Container"] = 8,
        ["Collection"] = 7,
        ["Index"] = 6,
        ["Movers"] = 6,
        ["Marketplace"] = 5,
        ["MarketplaceComparison"] = 4,
        ["Item"] = 3,
        ["Variant"] = 1,
    };

    /// <summary><c>DemandScore:WriteBatchSize</c>: rows per update statement (default 1000, TECH-3).</summary>
    [Range(1, 1000)]
    public int WriteBatchSize { get; set; } = 1000;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Weights is not null && Weights.Sum != 1m)
        {
            yield return new ValidationResult(
                string.Create(CultureInfo.InvariantCulture, $"The four DemandScore:Weights must add up to 1, but they add up to {Weights.Sum}."),
                [nameof(Weights)]);
        }

        if (EntryTiers is null)
        {
            yield break;
        }

        foreach (var (pageType, tier) in EntryTiers)
        {
            if (!KnownPageTypes.Contains(pageType))
            {
                yield return new ValidationResult($"DemandScore:EntryTiers names the unknown page type '{pageType}'.", [nameof(EntryTiers)]);
            }

            // Tier x 1,000,000 plus a score of at most 1,000,000 must fit the INT column release_priority.
            if (tier is < 0 or > 2000)
            {
                yield return new ValidationResult($"DemandScore:EntryTiers:{pageType} must be between 0 and 2000.", [nameof(EntryTiers)]);
            }
        }

        foreach (var scored in ScoredPageTypes.Where(scored => !EntryTiers.ContainsKey(scored)))
        {
            yield return new ValidationResult($"DemandScore:EntryTiers must give the scored page type '{scored}' a tier.", [nameof(EntryTiers)]);
        }
    }
}
