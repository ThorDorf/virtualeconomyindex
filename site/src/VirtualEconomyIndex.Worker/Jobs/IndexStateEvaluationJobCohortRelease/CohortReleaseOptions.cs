using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJobCohortRelease;

/// <summary>
/// The keys of the section <c>IndexationGate</c> that decide which pages enter a release cohort (task ING-050, SEO-2, architecture
/// section 8). The section's other keys are bound by the job and by the web application.
/// </summary>
public sealed class CohortReleaseOptions : IValidatableObject
{
    public const string SectionName = "IndexationGate";

    /// <summary><c>IndexationGate:Paused</c>: true makes the whole step a no-operation.</summary>
    public bool Paused { get; set; }

    /// <summary><c>IndexationGate:OpenFirstCohort</c>: opens cohort 1. SEO-035 sets it once the launch check passes (default false).</summary>
    public bool OpenFirstCohort { get; set; }

    /// <summary><c>IndexationGate:Cohorts</c>.</summary>
    [Required]
    public CohortOpeningOptions Cohorts { get; set; } = new();

    /// <summary><c>IndexationGate:MaximumReleaseDayPages</c>: pages one game update may add outside the cohort size (default 60).</summary>
    [Range(0, 100000)]
    public int MaximumReleaseDayPages { get; set; } = 60;

    /// <summary><c>IndexationGate:ReleaseDayWindowDays</c>: age in days up to which a game update counts as a release (default 30).</summary>
    [Range(0, 365)]
    public int ReleaseDayWindowDays { get; set; } = 30;

    /// <summary><c>IndexationGate:FirstVariantCohort</c>: the first cohort number that takes variant pages (default 4).</summary>
    [Range(1, 100)]
    public int FirstVariantCohort { get; set; } = 4;

    /// <summary>
    /// <c>IndexationGate:VariantMinimumMedianPrice</c>: a variant that is no knife or glove needs a median daily close above this
    /// price in United States dollars (default 500).
    /// </summary>
    [Range(0, 1000000)]
    public decimal VariantMinimumMedianPrice { get; set; } = 500m;

    /// <summary><c>IndexationGate:VariantMedianPriceDays</c>: the days before today whose closes give that median (default 30).</summary>
    [Range(1, 365)]
    public int VariantMedianPriceDays { get; set; } = 30;

    /// <summary><c>IndexationGate:CohortFillBatchSize</c>: pages given a cohort in one transaction (default 500).</summary>
    [Range(1, 1000)]
    public int CohortFillBatchSize { get; set; } = 500;

    /// <summary>
    /// <c>IndexationGate:CohortQuotas:&lt;cohort number&gt;:&lt;page type&gt;</c>: the most pages of that type the cohort takes. A
    /// type without a quota is limited only by the cohort size.
    /// </summary>
    public Dictionary<string, Dictionary<string, int>> CohortQuotas { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var (cohortNumber, quotas) in CohortQuotas)
        {
            if (!short.TryParse(cohortNumber, out _))
            {
                yield return new ValidationResult($"IndexationGate:CohortQuotas:{cohortNumber} is not a cohort number.");
            }

            foreach (var (pageType, quota) in quotas)
            {
                if (!CohortReleaseRules.CohortPageTypes.Contains(pageType, StringComparer.Ordinal) || quota < 0)
                {
                    yield return new ValidationResult($"IndexationGate:CohortQuotas:{cohortNumber}:{pageType} needs a programmatic page type and a quota of 0 or more.");
                }
            }
        }
    }
}

/// <summary><c>IndexationGate:Cohorts</c>.</summary>
public sealed class CohortOpeningOptions
{
    /// <summary>
    /// <c>IndexationGate:Cohorts:RequireIndexationThreshold</c>: when true the next cohort opens only after a weekly check decided
    /// <c>OpenNextCohort</c> (default false, SEO-2 of 2026-12-20).
    /// </summary>
    public bool RequireIndexationThreshold { get; set; }
}
