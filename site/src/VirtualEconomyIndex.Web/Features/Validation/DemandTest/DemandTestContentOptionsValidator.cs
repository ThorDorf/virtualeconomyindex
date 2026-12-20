using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Validation.Counter;

namespace VirtualEconomyIndex.Web.Features.Validation.DemandTest;

/// <summary>Checks the slot and choice keys at start, so a wrong key stops the host instead of failing a column later.</summary>
public sealed class DemandTestContentOptionsValidator : IValidateOptions<DemandTestContentOptions>
{
    /// <summary>The width of column <c>page_type</c> of <c>validation_sign_ups</c>.</summary>
    public const int MaximumSlotNameLength = 32;

    /// <summary>The width of column <c>choice_keys</c> of <c>validation_sign_ups</c>.</summary>
    public const int MaximumChoiceKeysLength = 200;

    public ValidateOptionsResult Validate(string? name, DemandTestContentOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var failures = new List<string>();
        foreach (var (slotName, experimentKeys) in options.Slots)
        {
            if (!ValidationOptionsValidator.IsValidKey(slotName) || slotName.Length > MaximumSlotNameLength)
            {
                failures.Add($"{DemandTestContentOptions.SectionName}:Slots:{slotName}: the slot name must be lower case letters, digits and hyphens, at most {MaximumSlotNameLength} characters.");
            }

            failures.AddRange(experimentKeys
                .Where(experimentKey => !options.Experiments.ContainsKey(experimentKey))
                .Select(experimentKey => $"{DemandTestContentOptions.SectionName}:Slots:{slotName}: the experiment '{experimentKey}' has no entry under Experiments."));
        }

        foreach (var (experimentKey, experiment) in options.Experiments)
        {
            var prefix = $"{DemandTestContentOptions.SectionName}:Experiments:{experimentKey}";
            failures.AddRange(experiment.Choices
                .Where(choice => !ValidationOptionsValidator.IsValidKey(choice))
                .Select(choice => $"{prefix}: the choice '{choice}' is not valid."));
            if (experiment.Choices.Distinct(StringComparer.Ordinal).Count() != experiment.Choices.Count)
            {
                failures.Add($"{prefix}: a choice is used twice.");
            }

            if (string.Join(',', experiment.Choices).Length > MaximumChoiceKeysLength)
            {
                failures.Add($"{prefix}: the choices together are longer than {MaximumChoiceKeysLength} characters.");
            }

            if (experiment.Arms.Count(arm => arm.IsDefault) > 1)
            {
                failures.Add($"{prefix}: more than one arm is marked IsDefault.");
            }
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
