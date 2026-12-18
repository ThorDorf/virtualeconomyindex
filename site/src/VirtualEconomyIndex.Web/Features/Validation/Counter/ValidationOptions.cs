using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Validation.Counter;

/// <summary>The <c>Validation</c> configuration section (defaults in <c>Configuration/Web.Validation.json</c>).</summary>
public sealed class ValidationOptions
{
    public const string SectionName = "Validation";

    public const string RateLimiterPolicyName = "ValidationEvents";

    /// <summary>When false the counter endpoint is not mapped.</summary>
    public bool Enabled { get; set; }

    [Required]
    public ValidationRateLimitOptions EventRateLimit { get; set; } = new();

    /// <summary>The registry: one entry per experiment, keyed by the lower-case experiment identifier, for example <c>val-e06</c>.</summary>
    public Dictionary<string, ExperimentOptions> Experiments { get; } = new(StringComparer.Ordinal);
}

public sealed class ValidationRateLimitOptions
{
    [Range(1, int.MaxValue)]
    public int PermitLimit { get; set; }

    [Range(1, int.MaxValue)]
    public int WindowSeconds { get; set; }
}

public sealed class ExperimentOptions
{
    public bool Enabled { get; set; }

    /// <summary>First day (UTC, inclusive) on which events are accepted.</summary>
    public DateOnly StartsOn { get; set; }

    /// <summary>Last day (UTC, inclusive) on which events are accepted.</summary>
    public DateOnly EndsOn { get; set; }

    public List<ArmOptions> Arms { get; } = [];

    public ArmRule ArmRule { get; set; } = ArmRule.Random;

    /// <summary>The allowed event names, for example <c>exposure</c>, <c>click</c>, <c>arrival</c>.</summary>
    public List<string> Events { get; } = [];
}

public sealed class ArmOptions
{
    public string Name { get; set; } = string.Empty;

    public double Weight { get; set; } = 1;
}

public enum ArmRule
{
    Random,
    Week,
}
