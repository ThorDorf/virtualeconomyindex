namespace VirtualEconomyIndex.Domain.Validation;

/// <summary>One row per address and demand test (data model section 2.7). It holds no cookie value, no address and no user identifier.</summary>
public sealed class ValidationSignUp
{
    public long Identifier { get; set; }
    public string ExperimentKey { get; set; } = string.Empty;
    public string ArmKey { get; set; } = string.Empty;
    public string NormalizedEmail { get; set; } = string.Empty;
    public string? ChoiceKeys { get; set; }
    public string PageType { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? NotifiedAtUtc { get; set; }
    public DateTime DeleteAfterUtc { get; set; }
}
