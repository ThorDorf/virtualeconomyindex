using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Validation.DemandTest;

/// <summary>The <c>Validation:DemandTest</c> configuration section (no configuration fragment: the task owns none, so the defaults are the property initialisers below).</summary>
public sealed class DemandTestOptions
{
    public const string SectionName = "Validation:DemandTest";

    /// <summary>Months between a sign-up and the day its row is deleted. The fixed sentence of the form says 12.</summary>
    [Range(1, 120)]
    public int RetentionMonths { get; set; } = 12;

    /// <summary>The largest request body the sign-up endpoint reads, in bytes.</summary>
    [Range(256, 65536)]
    public int MaximumBodyBytes { get; set; } = 4096;
}
