using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.IndexDefinitions.TradedValue;

/// <summary>The keys of <c>Indexes:Definitions:&lt;IndexSlug&gt;:Rule</c> that <see cref="TradedValueSelectionRule"/> reads.</summary>
public sealed class TradedValueRuleOptions : IValidatableObject
{
    /// <summary>The <c>source_price_daily.source_name</c> values whose price times volume is the traded value of a day; on a day with several the highest counts.</summary>
    [MinLength(1)]
    public string[] SourceNames { get; set; } = [];

    /// <summary>The number of days up to and including the as-of date that are examined.</summary>
    [Range(1, 366)]
    public int WindowDays { get; set; } = 30;

    /// <summary>The least number of days with trades within <see cref="WindowDays"/>.</summary>
    [Range(1, 366)]
    public int MinimumTradedDays { get; set; } = 25;

    /// <summary>The least number of daily closes in the year before the as-of date; one young constituent would cut the calculated past of the index short.</summary>
    [Range(0, 365)]
    public int MinimumHistoryDays { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MinimumTradedDays > WindowDays)
        {
            yield return new ValidationResult($"{nameof(MinimumTradedDays)} must not exceed {nameof(WindowDays)}.", [nameof(MinimumTradedDays), nameof(WindowDays)]);
        }
    }
}
