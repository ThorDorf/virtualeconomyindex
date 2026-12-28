using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.PriceDayRecoveryJob;

/// <summary>The <c>PriceDayRecovery</c> configuration section, with its defaults in <c>Configuration/Worker.PriceDayRecoveryJob.json</c>.</summary>
public sealed class PriceDayRecoveryJobOptions : IValidatableObject
{
    public const string SectionName = "PriceDayRecovery";

    /// <summary>The first day (UTC) without hourly prices of its own.</summary>
    [Required]
    public DateOnly? FirstDay { get; set; }

    /// <summary>The last such day at most: the job stops at the day before it runs, because the repaired version may go live on any day up to this one.</summary>
    [Required]
    public DateOnly? LastDay { get; set; }

    /// <summary>
    /// The games whose earlier prices the observations alone do not give: the price comes from sales of which only the newest are
    /// stored, or depends on when a player last reported it, or the game brings its own hours.
    /// </summary>
    public IList<string> ExcludedGames { get; } = [];

    /// <summary>A marketplace without any observation for this long before the end of the day was not read then, so its older prices do not count.</summary>
    [Range(1, 168)]
    public int MarketplaceMaximumSilenceHours { get; set; } = 6;

    /// <summary>The width of the range of variant identifiers one statement reads.</summary>
    [Range(1, 1_000_000)]
    public int VariantsPerStatement { get; set; } = 2000;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (LastDay < FirstDay)
        {
            yield return new ValidationResult("The last day is before the first.", [nameof(LastDay)]);
        }
    }
}
