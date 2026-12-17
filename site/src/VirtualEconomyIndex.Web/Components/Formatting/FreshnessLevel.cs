namespace VirtualEconomyIndex.Web.Components.Formatting;

/// <summary>How old an observation is, by the thresholds in <see cref="FreshnessOptions"/>.</summary>
public enum FreshnessLevel
{
    /// <summary>Younger than <see cref="FreshnessOptions.AgeingAfterMinutes"/>.</summary>
    Fresh,

    /// <summary>At least <see cref="FreshnessOptions.AgeingAfterMinutes"/> and younger than <see cref="FreshnessOptions.StaleAfterMinutes"/>.</summary>
    Ageing,

    /// <summary>At least <see cref="FreshnessOptions.StaleAfterMinutes"/>.</summary>
    Stale,
}
