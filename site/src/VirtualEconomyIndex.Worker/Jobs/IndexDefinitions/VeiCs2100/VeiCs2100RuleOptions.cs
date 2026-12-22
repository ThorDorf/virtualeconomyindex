using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Worker.Jobs.IndexCalculationJob.Contracts;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.VeiCs2100;

/// <summary>
/// The section <c>Indexes:Definitions:cs2-100:Rule</c> (task ING-037; product specification section 4.2, row "VEI CS2 100"): the
/// thresholds of the selection rule. The defaults are the documented values.
/// </summary>
public sealed class VeiCs2100RuleOptions : IValidatableObject
{
    /// <summary>The slug of the index this rule selects for (product specification section 3.14).</summary>
    public const string IndexSlug = "cs2-100";

    /// <summary>The configuration path of the rule's section.</summary>
    public static string SectionName { get; } = $"{IndexDefinitionOptions.SectionPath(IndexSlug)}:Rule";

    /// <summary>
    /// <c>ItemClassKeys</c>: the <c>item_classes.class_key</c> values whose variants are candidates. There is no default in code:
    /// the configuration binder appends to an array that already holds values, so the list comes from the fragment only.
    /// </summary>
    [MinLength(1)]
    public string[] ItemClassKeys { get; set; } = [];

    /// <summary><c>MinimumMarketplaces</c>: the least <c>reference_price_daily.marketplace_count</c> of an eligible day.</summary>
    [Range(1, 255)]
    public int MinimumMarketplaces { get; set; } = 3;

    /// <summary><c>WindowDays</c>: the number of days up to and including the as-of date that are examined.</summary>
    [Range(1, 366)]
    public int WindowDays { get; set; } = 30;

    /// <summary><c>MinimumEligibleDays</c>: the least number of eligible days within <see cref="WindowDays"/>.</summary>
    [Range(1, 366)]
    public int MinimumEligibleDays { get; set; } = 25;

    /// <summary><c>FirstRebalanceWindowDays</c>: <see cref="WindowDays"/> while the index has no constituents.</summary>
    [Range(1, 366)]
    public int FirstRebalanceWindowDays { get; set; } = 16;

    /// <summary><c>FirstRebalanceMinimumEligibleDays</c>: <see cref="MinimumEligibleDays"/> while the index has no constituents.</summary>
    [Range(1, 366)]
    public int FirstRebalanceMinimumEligibleDays { get; set; } = 14;

    /// <summary><c>MinimumPrice</c>: the least reference price (the newest daily close of the window), in dollars.</summary>
    [Range(typeof(decimal), "0", "1000000")]
    public decimal MinimumPrice { get; set; } = 5.00m;

    /// <summary><c>MinimumLiquidityScore</c>: the least <c>reference_prices.liquidity_score</c>.</summary>
    [Range(0, 100)]
    public int MinimumLiquidityScore { get; set; } = 50;

    /// <summary>
    /// <c>MaximumWeightPercent</c>: the cap on one weight. The selection rule does not read it: the rebalance (ING-036) passes it
    /// to the index weighting calculator. It is validated here because it belongs to this definition.
    /// </summary>
    [Range(typeof(decimal), "0.0001", "100", ParseLimitsInInvariantCulture = true)]
    public decimal MaximumWeightPercent { get; set; } = 5m;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MinimumEligibleDays > WindowDays)
        {
            yield return new ValidationResult(
                $"{nameof(MinimumEligibleDays)} must not exceed {nameof(WindowDays)}.",
                [nameof(MinimumEligibleDays), nameof(WindowDays)]);
        }

        if (FirstRebalanceMinimumEligibleDays > FirstRebalanceWindowDays)
        {
            yield return new ValidationResult(
                $"{nameof(FirstRebalanceMinimumEligibleDays)} must not exceed {nameof(FirstRebalanceWindowDays)}.",
                [nameof(FirstRebalanceMinimumEligibleDays), nameof(FirstRebalanceWindowDays)]);
        }

        if (ItemClassKeys is not null && ItemClassKeys.Any(string.IsNullOrWhiteSpace))
        {
            yield return new ValidationResult($"{nameof(ItemClassKeys)} must not hold an empty key.", [nameof(ItemClassKeys)]);
        }
    }
}
