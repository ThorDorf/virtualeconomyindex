using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Components.Formatting;

/// <summary>The <c>Freshness</c> configuration section, with its defaults in <c>Configuration/Web.Freshness.json</c>.</summary>
public sealed class FreshnessOptions : IValidatableObject
{
    public const string SectionName = "Freshness";

    /// <summary>From this age in minutes an observation is ageing.</summary>
    [Range(1, int.MaxValue)]
    public int AgeingAfterMinutes { get; set; } = 15;

    /// <summary>From this age in minutes an observation is stale; above <see cref="AgeingAfterMinutes"/>.</summary>
    [Range(1, int.MaxValue)]
    public int StaleAfterMinutes { get; set; } = 360;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StaleAfterMinutes <= AgeingAfterMinutes)
        {
            yield return new ValidationResult(
                "Freshness:StaleAfterMinutes must be above Freshness:AgeingAfterMinutes.",
                [nameof(StaleAfterMinutes)]);
        }
    }
}
