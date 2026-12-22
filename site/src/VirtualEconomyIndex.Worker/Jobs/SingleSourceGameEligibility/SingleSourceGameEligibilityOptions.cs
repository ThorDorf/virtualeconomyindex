using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.SingleSourceGameEligibility;

/// <summary>The key of the section <c>IndexationGate</c> that <see cref="SingleSourceGameEligibilityStep"/> reads.</summary>
public sealed class SingleSourceGameEligibilityOptions : IValidatableObject
{
    public const string SectionName = "IndexationGate";

    /// <summary><c>IndexationGate:SingleSourceGames:&lt;game slug&gt;</c>: the games judged by one price source. Empty by default.</summary>
    public Dictionary<string, SingleSourceGameRule> SingleSourceGames { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var (gameSlug, rule) in SingleSourceGames)
        {
            if (rule.MinimumHistoryDays < 1)
            {
                yield return new ValidationResult($"IndexationGate:SingleSourceGames:{gameSlug}:MinimumHistoryDays must be at least 1.", [nameof(SingleSourceGames)]);
            }
        }
    }
}

/// <summary>The rule of one game with one price source (product specification section 2.7).</summary>
public sealed class SingleSourceGameRule
{
    public int MinimumHistoryDays { get; set; } = 30;

    /// <summary>False for a game whose pages show no images.</summary>
    public bool RequiresImage { get; set; } = true;

    /// <summary><c>release_cohorts.cohort_number</c> of the game's own cohort, which its passing item pages enter; null for none.</summary>
    public short? CohortNumber { get; set; }
}
