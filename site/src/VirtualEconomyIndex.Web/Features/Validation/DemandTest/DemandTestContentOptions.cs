namespace VirtualEconomyIndex.Web.Features.Validation.DemandTest;

/// <summary>
/// The parts of the <c>Validation</c> section that only the demand-test forms read: <c>Slots</c> (the experiments each slot
/// shows) and, per experiment, <c>Choices</c> and which arm is the default. Dates, arms and events are read from the registry
/// of the counter (<c>ValidationOptions</c>).
/// </summary>
public sealed class DemandTestContentOptions
{
    public const string SectionName = "Validation";

    /// <summary>Slot name to the experiment keys shown there, in order. Slot names are at most 32 characters (column <c>page_type</c>).</summary>
    public Dictionary<string, List<string>> Slots { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, DemandTestExperimentContentOptions> Experiments { get; } = new(StringComparer.Ordinal);
}

public sealed class DemandTestExperimentContentOptions
{
    /// <summary>The optional tick boxes: lower-case keys with hyphens; the label of each is the resource <c>&lt;experiment&gt;.Choice.&lt;key&gt;</c>.</summary>
    public List<string> Choices { get; } = [];

    /// <summary>Only the name and <c>IsDefault</c> of each arm are read here.</summary>
    public List<DemandTestArmContentOptions> Arms { get; } = [];
}

public sealed class DemandTestArmContentOptions
{
    public string Name { get; set; } = string.Empty;

    /// <summary>The arm that is rendered as ordinary HTML for a visitor without script.</summary>
    public bool IsDefault { get; set; }
}
