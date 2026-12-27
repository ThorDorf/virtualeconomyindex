using Microsoft.Extensions.Configuration;

namespace VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;

/// <summary>
/// One index definition, bound from <c>Indexes:Definitions:&lt;IndexSlug&gt;</c> with the keys of architecture section 8 (POS-3).
/// The section key is the slug and the <c>configuration_key</c> of the <c>indexes</c> row. A definition may hold further keys of
/// its own selection rule (for example <c>Rule</c>); the rule reads them under <see cref="SectionPath(string)"/>.
/// </summary>
public sealed class IndexDefinitionOptions
{
    /// <summary>The section that holds one child section per index.</summary>
    public const string DefinitionsSectionName = "Indexes:Definitions";

    /// <summary>The <see cref="Weighting"/> of an index whose value comes from an <see cref="IIndexDirectValueProvider"/>.</summary>
    public const string DirectValueWeighting = "DirectValue";

    /// <summary>
    /// The <see cref="Weighting"/> of an index that moves exactly as the cost of its basket: the value a selection rule gives an item
    /// is the number of it in the basket, and its weight is what that number costs.
    /// </summary>
    public const string BasketCostWeighting = "BasketCost";

    /// <summary>The section key: the index slug and <c>indexes.configuration_key</c>. Set by <see cref="Read"/>, not bound.</summary>
    public string Slug { get; set; } = string.Empty;

    /// <summary><c>Name</c>: the display name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary><c>GameSlug</c>: the game, empty for a composite index.</summary>
    public string? GameSlug { get; set; }

    /// <summary><c>SelectionRule</c>: the <see cref="IIndexSelectionRule.SelectionRuleName"/> or <see cref="IIndexDirectValueProvider.SelectionRuleName"/> that serves this index.</summary>
    public string SelectionRule { get; set; } = string.Empty;

    /// <summary><c>ConstituentCount</c>: the number of constituents a rebalance selects; 0 means no limit.</summary>
    public int ConstituentCount { get; set; }

    /// <summary>
    /// <c>MinimumConstituents</c>: the first constitution waits for this many priced candidates, because the base date is the
    /// first day the index has its full set; 0 means <see cref="ConstituentCount"/>. A rebalance with fewer keeps the constituents it has.
    /// </summary>
    public int MinimumConstituents { get; set; }

    /// <summary><c>Weighting</c>: for example <c>CapitalisationWeightedCapped</c>, <c>Equal</c> or <see cref="DirectValueWeighting"/>.</summary>
    public string Weighting { get; set; } = string.Empty;

    /// <summary><c>RebalanceDayOfMonth</c>: the day of the month on which the constituents are replaced.</summary>
    public int RebalanceDayOfMonth { get; set; }

    /// <summary><c>BaseValue</c>: the value on the base date, 1000 unless the definition says otherwise (PROD-3).</summary>
    public decimal BaseValue { get; set; } = 1000m;

    /// <summary><c>BaseDateUtc</c>: the earliest base date as <c>yyyy-MM-dd</c>; empty keeps the index switched off. The first constitution stores the day it happens.</summary>
    public string? BaseDateUtc { get; set; }

    /// <summary>
    /// <c>FirstCloseDate</c>, for an index with a direct value only: the first day whose daily close counted everything, as
    /// <c>yyyy-MM-dd</c>. Daily closes of earlier days are removed; empty keeps every close.
    /// </summary>
    public DateOnly? FirstCloseDate { get; set; }

    /// <summary>
    /// <c>HasNoPastLine</c>: no values are calculated for the days before the index existed, because the source of the older prices
    /// allows them on our own item pages only, while the values of an index can be downloaded.
    /// </summary>
    public bool HasNoPastLine { get; set; }

    /// <summary>True when <see cref="Weighting"/> is <see cref="DirectValueWeighting"/> (any letter case, as the configuration sync job reads it).</summary>
    public bool IsDirectValue => string.Equals(Weighting?.Trim(), DirectValueWeighting, StringComparison.OrdinalIgnoreCase);

    /// <summary>True when the index is the cost of a fixed basket: <see cref="Weighting"/> is <see cref="BasketCostWeighting"/>.</summary>
    public bool IsBasketCost => string.Equals(Weighting?.Trim(), BasketCostWeighting, StringComparison.OrdinalIgnoreCase);

    /// <summary>The configuration path of the definition of <paramref name="slug"/>.</summary>
    public static string SectionPath(string slug) => $"{DefinitionsSectionName}:{slug}";

    /// <summary>Binds the definition of <paramref name="slug"/>; null when the section does not exist.</summary>
    public static IndexDefinitionOptions? Read(IConfiguration configuration, string slug)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);

        var section = configuration.GetSection(SectionPath(slug));
        if (!section.Exists())
        {
            return null;
        }

        var definition = new IndexDefinitionOptions();
        section.Bind(definition);
        definition.Slug = slug;
        return definition;
    }
}
