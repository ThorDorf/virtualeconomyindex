using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Validation.DemandTest;

/// <summary>
/// The parts of the <c>Validation</c> configuration section that the demand tests read (task VAL-005): the slots, and
/// per experiment the dates, the arms with their <c>IsDefault</c> flag and the optional choices. Bound from the same
/// section as the counter's options; every switch is off by default.
/// </summary>
public sealed class DemandTestOptions
{
    /// <summary>When false no slot renders and the sign-up endpoint is not mapped.</summary>
    public bool Enabled { get; set; }

    /// <summary>How many months a sign-up is kept before the retention rule deletes it.</summary>
    [Range(1, 120)]
    public int SignUpRetentionMonths { get; set; } = 12;

    /// <summary>Per slot name, the keys of the experiments that slot renders, in order.</summary>
    public Dictionary<string, List<string>> Slots { get; } = new(StringComparer.Ordinal);

    /// <summary>The registry, keyed by the lower-case experiment identifier.</summary>
    public Dictionary<string, DemandTestExperimentOptions> Experiments { get; } = new(StringComparer.Ordinal);
}

/// <summary>One experiment as the demand tests read it.</summary>
public sealed class DemandTestExperimentOptions
{
    public bool Enabled { get; set; }

    /// <summary>First day (UTC, inclusive) on which the experiment runs.</summary>
    public DateOnly StartsOn { get; set; }

    /// <summary>Last day (UTC, inclusive) on which the experiment runs.</summary>
    public DateOnly EndsOn { get; set; }

    /// <summary><c>Random</c> or <c>Week</c>, passed to <c>validation.js</c>.</summary>
    public string ArmRule { get; set; } = "Random";

    public List<DemandTestArmOptions> Arms { get; } = [];

    /// <summary>The keys of the optional tick boxes of the form.</summary>
    public List<string> Choices { get; } = [];
}

/// <summary>One arm of an experiment.</summary>
public sealed class DemandTestArmOptions
{
    public string Name { get; set; } = string.Empty;

    public double Weight { get; set; } = 1;

    /// <summary>The arm rendered as ordinary HTML for visitors without script.</summary>
    public bool IsDefault { get; set; }
}
