using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Validation.DemandTest;

/// <summary>What the <c>DemandTestForm</c> partial is written from. <see cref="Email"/> is the property the email field edits.</summary>
public sealed class DemandTestFormModel
{
    public const string ActionPath = "/validation/sign-ups/";

    /// <summary>The names of the posted fields; the endpoint reads exactly these.</summary>
    public const string ExperimentKeyField = "ExperimentKey";
    public const string ArmKeyField = "ArmKey";
    public const string SlotNameField = "SlotName";
    public const string EmailField = "Email";
    public const string ChoicesField = "Choices";
    public const string HoneypotField = "Website";

    public string ExperimentKey { get; init; } = string.Empty;

    public string ArmKey { get; init; } = string.Empty;

    public string SlotName { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string? Sentence { get; init; }

    public IReadOnlyList<DemandTestChoice> Choices { get; init; } = [];

    public required DemandTestText Text { get; init; }

    [EmailAddress]
    public string? Email { get; set; }
}

/// <summary>One optional tick box.</summary>
public sealed record DemandTestChoice(string Key, string Label);
