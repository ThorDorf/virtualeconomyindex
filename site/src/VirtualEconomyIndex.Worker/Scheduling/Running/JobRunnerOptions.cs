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

    /// <summary>
    /// The time a step is told to stop after, so that a long job shares the call with the others. A step that cannot stop
    /// halfway is only cancelled after its own <c>TimeoutSeconds</c> or at the end of the call.
    /// </summary>
    [Range(1, 3600)]
    public int StepSeconds { get; set; } = 45;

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

    /// <summary>
    /// An interval job may start this much before its interval is over, but never before half of it. Calls come
    /// at fixed times and a job starts somewhere inside a call, so without this a job of 300 seconds would miss every second
    /// call and prices would be twice as old.
    /// </summary>
    [Range(0, 3600)]
    public int EarlyStartSeconds { get; set; }

    /// <summary>
    /// The jobs that go first in a call, in this order; <c>*</c> stands for any text. Prices come first, so that they stay
    /// fresh however many other jobs there are.
    /// </summary>
    public IList<string> FirstJobs { get; } = [];

    /// <summary>The jobs that use the time the others leave, such as history imports; a name listed here is never a first job.</summary>
    public IList<string> LastJobs { get; } = [];

    /// <summary>When last jobs have waited longer than this, the one that waited longest goes before all others, one in each call.</summary>
    [Range(0, 604800)]
    public int LastJobMaximumWaitSeconds { get; set; } = 900;

    /// <summary>
    /// For this long after a failure a job goes behind the others of its place. Then it gets its turn again, because a call that is
    /// always full would otherwise never reach it.
    /// </summary>
    [Range(0, 604800)]
    public int FailedJobStepsBackSeconds { get; set; } = 900;

    /// <summary>What follows a step (<c>IJobStepCompletedHandler</c>) is left behind after this long, so that it cannot keep the lock either.</summary>
    [Range(1, 3600)]
    public int HandlerSeconds { get; set; } = 30;

    public TimeSpan StepBudget => TimeSpan.FromSeconds(StepBudgetSeconds);

    public TimeSpan MinimumStep => TimeSpan.FromSeconds(MinimumStepSeconds);

    public TimeSpan AbandonedStepGrace => TimeSpan.FromSeconds(AbandonedStepGraceSeconds);
}
