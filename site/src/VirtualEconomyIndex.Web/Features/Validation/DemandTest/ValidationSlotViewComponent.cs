using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Features.Validation.DemandTest;

/// <summary>
/// <c>&lt;vc:validation-slot name="…" /&gt;</c> (task VAL-005, convention W16): renders the experiments configured under
/// <c>Validation:Slots:&lt;name&gt;</c> that are enabled and inside their dates, each wrapped for <c>validation.js</c>,
/// which picks one arm. Without script only the arm marked <c>IsDefault</c> is shown. Otherwise it renders nothing.
/// The page never reads experiment configuration.
/// </summary>
public sealed class ValidationSlotViewComponent : ViewComponent
{
    private readonly IOptionsMonitor<DemandTestOptions> options;
    private readonly IStringLocalizer<ValidationSlotViewComponent> localizer;
    private readonly TimeProvider timeProvider;

    public ValidationSlotViewComponent(
        IOptionsMonitor<DemandTestOptions> options,
        IStringLocalizer<ValidationSlotViewComponent> localizer,
        TimeProvider timeProvider)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
        this.timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    }

    /// <summary>Renders the slot.</summary>
    /// <param name="name">The slot name, for example <c>item-page-after-comparison</c>. Required.</param>
    public IViewComponentResult Invoke(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var current = options.CurrentValue;
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var experiments = new List<ValidationSlotExperimentModel>();
        foreach (var (key, experiment) in DemandTestSchedule.LiveExperiments(current, name, today))
        {
            var title = localizer["Title." + key];
            var sentence = localizer["Sentence." + key];
            if (title.ResourceNotFound || sentence.ResourceNotFound)
            {
                // An experiment without its wording is never shown.
                continue;
            }

            var choices = experiment.Choices
                .Select(choice => (Key: choice, Label: localizer["Choice." + key + "." + choice]))
                .Where(choice => !choice.Label.ResourceNotFound)
                .Select(choice => new DemandTestChoiceModel(choice.Key, choice.Label.Value))
                .ToArray();

            DemandTestFormModel BuildForm(string arm) => new(
                ExperimentKey: key,
                ArmKey: arm,
                PageType: name,
                NotBuiltLabel: localizer["NotBuilt"].Value,
                Title: title.Value,
                Sentence: sentence.Value,
                EmailLabel: localizer["EmailLabel"].Value,
                ChoicesLegend: localizer["ChoicesLegend"].Value,
                Choices: choices,
                HoneypotLabel: localizer["HoneypotLabel"].Value,
                ButtonText: localizer["NotifyMe"].Value,
                FixedSentence: localizer["FixedSentence", current.SignUpRetentionMonths].Value);

            var defaultArm = experiment.Arms.FirstOrDefault(arm => arm.IsDefault);
            experiments.Add(new ValidationSlotExperimentModel(
                ExperimentKey: key,
                ArmsAttribute: string.Join(',', experiment.Arms.Select(arm => arm.Name + ":" + arm.Weight.ToString(CultureInfo.InvariantCulture))),
                ArmRule: experiment.ArmRule.ToLowerInvariant(),
                ArmForms: experiment.Arms.Select(arm => BuildForm(arm.Name)).ToArray(),
                DefaultForm: defaultArm is null ? null : BuildForm(defaultArm.Name)));
        }

        if (experiments.Count == 0)
        {
            return Content(string.Empty);
        }

        return View("/Features/Validation/DemandTest/ValidationSlot.cshtml", new ValidationSlotViewModel(experiments));
    }
}
