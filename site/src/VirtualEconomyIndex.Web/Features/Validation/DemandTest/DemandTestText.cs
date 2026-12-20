using System.Resources;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;

namespace VirtualEconomyIndex.Web.Features.Validation.DemandTest;

/// <summary>
/// The text of the demand-test forms, read through <see cref="IStringLocalizer"/> from <c>DemandTestText.resx</c> in this
/// folder. The resource file sits beside the code (the task owns no path under <c>Resources/</c>), so the localizer is made
/// from the resource manager directly instead of through <c>IStringLocalizer&lt;T&gt;</c>, whose lookup adds <c>Resources</c>
/// to the name. Experiment text is stored as <c>&lt;experiment&gt;.Title</c> and <c>&lt;experiment&gt;.Sentence</c>, optionally per arm as
/// <c>&lt;experiment&gt;.&lt;arm&gt;.Title</c>, and each choice label as <c>&lt;experiment&gt;.Choice.&lt;choice&gt;</c>.
/// </summary>
public class DemandTestText
{
    public const string ResourceBaseName = "VirtualEconomyIndex.Web.Features.Validation.DemandTest.DemandTestText";

    private readonly ResourceManagerStringLocalizer localizer;

    public DemandTestText()
    {
        var assembly = typeof(DemandTestText).Assembly;
        localizer = new ResourceManagerStringLocalizer(
            new ResourceManager(ResourceBaseName, assembly),
            assembly,
            ResourceBaseName,
            new ResourceNamesCache(),
            NullLogger.Instance);
    }

    public virtual string NotBuiltYetLabel => localizer["NotBuiltYetLabel"].Value;

    public virtual string FixedSentence => localizer["FixedSentence"].Value;

    public virtual string EmailLabel => localizer["EmailLabel"].Value;

    public virtual string ChoicesLegend => localizer["ChoicesLegend"].Value;

    public virtual string SubmitButton => localizer["SubmitButton"].Value;

    public virtual string HoneypotLabel => localizer["HoneypotLabel"].Value;

    /// <summary>The title of an experiment, for an arm when the arm has its own, or <c>null</c> when there is none.</summary>
    public virtual string? Title(string experimentKey, string armName) => Find($"{experimentKey}.{armName}.Title") ?? Find($"{experimentKey}.Title");

    /// <summary>The one sentence below the title, or <c>null</c> when there is none.</summary>
    public virtual string? Sentence(string experimentKey, string armName) => Find($"{experimentKey}.{armName}.Sentence") ?? Find($"{experimentKey}.Sentence");

    public virtual string ChoiceLabel(string experimentKey, string choice) => Find($"{experimentKey}.Choice.{choice}") ?? choice;

    private string? Find(string name)
    {
        var value = localizer[name];
        return value.ResourceNotFound ? null : value.Value;
    }
}
