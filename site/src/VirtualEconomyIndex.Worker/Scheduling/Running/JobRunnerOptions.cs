using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Scheduling.Running;

/// <summary>
/// The call-level keys of the <c>Jobs</c> section (architecture section 8), with their defaults in
/// <c>Configuration/Worker.Scheduling.json</c>. The per-job sections <c>Jobs:&lt;Name&gt;</c> are read by
/// <see cref="JobScheduleReader"/>. <see cref="MinimumStepSeconds"/> must be below <see cref="StepBudgetSeconds"/>.
/// </summary>
public sealed class JobRunnerOptions
{
    public const string SectionName = "Jobs";

    /// <summary>Master switch of <c>/jobs/run</c>; <c>--run-job</c> works whatever its value (architecture section 4.1).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Time one <c>/jobs/run</c> call may spend on steps (decision TECH-4).</summary>
    [Range(1, 3600)]
    public int StepBudgetSeconds { get; set; } = 45;

    /// <summary>No new step starts with less budget left than this.</summary>
    [Range(1, 3600)]
    public int MinimumStepSeconds { get; set; } = 10;

    /// <summary>A <c>Running</c> step older than the budget plus this is marked abandoned.</summary>
    [Range(0, 86400)]
    public int AbandonedStepGraceSeconds { get; set; } = 120;

    /// <summary>The interval set in the simply.com URL cron; <c>/owner/status/</c> flags a missing call after 3 intervals.</summary>
    [Range(1, 86400)]
    public int CallIntervalSeconds { get; set; } = 300;

    /// <summary>
    /// The named rate limit policy on <c>/jobs/run</c>. The Worker project cannot reference the Web project's
    /// <c>RateLimitingPolicyNames</c>, so the name is configuration.
    /// </summary>
    [Required]
    public string RateLimitPolicyName { get; set; } = "SignIn";

    public TimeSpan StepBudget => TimeSpan.FromSeconds(StepBudgetSeconds);

    public TimeSpan MinimumStep => TimeSpan.FromSeconds(MinimumStepSeconds);

    public TimeSpan AbandonedStepGrace => TimeSpan.FromSeconds(AbandonedStepGraceSeconds);
}
