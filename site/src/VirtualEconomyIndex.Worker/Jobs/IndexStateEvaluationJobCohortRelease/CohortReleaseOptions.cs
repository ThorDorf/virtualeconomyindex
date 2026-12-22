using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJobCohortRelease;

/// <summary>The keys of the section <c>IndexationGate</c> that <see cref="CohortReleaseStep"/> reads (decision SEO-2).</summary>
public sealed class CohortReleaseOptions : IValidatableObject
{
    public const string SectionName = "IndexationGate";

    /// <summary><c>IndexationGate:OpenFirstCohort</c>: cohort 1 opens at the next evaluation; set once the launch check passes (SEO-035).</summary>
    public bool OpenFirstCohort { get; set; }

    [Required]
    public CohortOpeningOptions Cohorts { get; set; } = new();

    /// <summary><c>IndexationGate:MaximumReleaseDayPages</c>: pages one game update may bring in outside the cohort size (default 60).</summary>
    [Range(0, 10000)]
    public int MaximumReleaseDayPages { get; set; } = 60;

    /// <summary><c>IndexationGate:ReleaseDayWindowDays</c>: for how long after its publication an update admits pages (default 30).</summary>
    [Range(1, 365)]
    public int ReleaseDayWindowDays { get; set; } = 30;

    /// <summary><c>IndexationGate:FirstVariantCohort</c>: the first cohort that takes variant pages (default 4).</summary>
    [Range(1, 1000)]
    public int FirstVariantCohort { get; set; } = 4;

    /// <summary>
    /// <c>IndexationGate:MinimumAgreeingMarketplaces</c>: an item or container page enters a cohort only when the reference price of its
    /// item rests on this many marketplaces after the outlier rule (default 3), so no page opens with a price set by one absurd ask.
    /// </summary>
    [Range(1, 100)]
    public int MinimumAgreeingMarketplaces { get; set; } = 3;

    /// <summary><c>IndexationGate:FirstPilotCohort</c>: cohorts from this number on belong to one game each (EXP-045) and stay outside the sequence (default 90).</summary>
    [Range(2, 1000)]
    public int FirstPilotCohort { get; set; } = 90;

    /// <summary><c>IndexationGate:VariantMinimumMedianPrice</c>: a variant that is no knife or glove needs a higher median price, in United States dollars (default 500).</summary>
    [Range(0, 1000000)]
    public decimal VariantMinimumMedianPrice { get; set; } = 500m;

    /// <summary><c>IndexationGate:VariantMedianPriceDays</c>: the days of daily closes behind that median (default 30).</summary>
    [Range(1, 3650)]
    public int VariantMedianPriceDays { get; set; } = 30;

    /// <summary><c>IndexationGate:CohortFillBatchSize</c>: pages released per transaction (default 500).</summary>
    [Range(1, 1000)]
    public int CohortFillBatchSize { get; set; } = 500;

    /// <summary><c>IndexationGate:CohortQuotas:&lt;cohort number&gt;:&lt;page type&gt;</c>: the most pages of a type that a cohort takes (search playbook section 2.4).</summary>
    public Dictionary<int, Dictionary<PageType, int>> CohortQuotas { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CohortQuotas.Values.Any(quotas => quotas.Values.Any(quota => quota < 0)))
        {
            yield return new ValidationResult("IndexationGate:CohortQuotas may not hold a negative number.", [nameof(CohortQuotas)]);
        }
    }
}

/// <summary><c>IndexationGate:Cohorts</c>.</summary>
public sealed class CohortOpeningOptions
{
    /// <summary>When true, the next cohort also waits for a newer weekly check that says <c>OpenNextCohort</c> (default false, SEO-2).</summary>
    public bool RequireIndexationThreshold { get; set; }
}
