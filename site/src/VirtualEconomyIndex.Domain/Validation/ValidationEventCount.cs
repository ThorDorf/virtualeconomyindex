namespace VirtualEconomyIndex.Domain.Validation;

/// <summary>One counter per day, experiment, arm and event (data model section 2.7). It has no identifier and no creation time.</summary>
public sealed class ValidationEventCount
{
    public DateOnly EventDate { get; set; }
    public string ExperimentKey { get; set; } = string.Empty;
    public string ArmKey { get; set; } = string.Empty;
    public string EventName { get; set; } = string.Empty;
    public long EventCount { get; set; }
}
