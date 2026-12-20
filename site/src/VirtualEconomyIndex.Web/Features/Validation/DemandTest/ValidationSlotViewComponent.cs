using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Validation.Counter;

namespace VirtualEconomyIndex.Web.Features.Validation.DemandTest;

/// <summary>
/// <c>&lt;vc:validation-slot name="..." /&gt;</c> (task VAL-005): renders the experiments listed under
/// <c>Validation:Slots:&lt;name&gt;</c> that are enabled and inside their dates, each as an element <c>validation.js</c> picks an
/// arm for. Without script only the arm marked <c>IsDefault</c> is shown, as ordinary HTML inside <c>&lt;noscript&gt;</c>; an
/// unknown slot, a switched-off experiment or an experiment without text renders nothing.
/// </summary>
public sealed class ValidationSlotViewComponent(
    IOptions<ValidationOptions> validationOptions,
    IOptions<DemandTestContentOptions> contentOptions,
    DemandTestText text,
    TimeProvider timeProvider) : ViewComponent
{
    public const string ViewPath = "/Features/Validation/DemandTest/Views/Slot.cshtml";

    /// <summary>The name of the slot, as written in the page template and in <c>Validation:Slots</c>.</summary>
    public IViewComponentResult Invoke(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var registry = validationOptions.Value;
        var content = contentOptions.Value;
        if (!registry.Enabled || !content.Slots.TryGetValue(name, out var experimentKeys))
        {
            return Content(string.Empty);
        }

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var experiments = new List<SlotExperimentViewModel>();
        foreach (var experimentKey in experimentKeys)
        {
            if (registry.Experiments.TryGetValue(experimentKey, out var experiment)
                && content.Experiments.TryGetValue(experimentKey, out var experimentContent)
                && experiment.Enabled
                && today >= experiment.StartsOn
                && today <= experiment.EndsOn
                && Build(name, experimentKey, experiment, experimentContent) is { } model)
            {
                experiments.Add(model);
            }
        }

        return experiments.Count == 0
            ? Content(string.Empty)
            : View(ViewPath, new ValidationSlotViewModel(experiments));
    }

    private SlotExperimentViewModel? Build(string slotName, string experimentKey, ExperimentOptions experiment, DemandTestExperimentContentOptions content)
    {
        var arms = new List<SlotArmViewModel>();
        foreach (var arm in experiment.Arms)
        {
            var title = text.Title(experimentKey, arm.Name);
            if (title is null)
            {
                // No text, no form: a form without its own title could not say what is not built.
                return null;
            }

            arms.Add(new SlotArmViewModel(
                arm.Name,
                content.Arms.Any(armContent => armContent.IsDefault && string.Equals(armContent.Name, arm.Name, StringComparison.Ordinal)),
                new DemandTestFormModel
                {
                    ExperimentKey = experimentKey,
                    ArmKey = arm.Name,
                    SlotName = slotName,
                    Title = title,
                    Sentence = text.Sentence(experimentKey, arm.Name),
                    Choices = content.Choices.Select(choice => new DemandTestChoice(choice, text.ChoiceLabel(experimentKey, choice))).ToList(),
                    Text = text,
                }));
        }

        var armsAttribute = string.Join(',', experiment.Arms.Select(arm => $"{arm.Name}:{arm.Weight.ToString("R", CultureInfo.InvariantCulture)}"));
        var rule = experiment.ArmRule == ArmRule.Week ? "week" : "random";
        return new SlotExperimentViewModel(experimentKey, armsAttribute, rule, arms);
    }
}
