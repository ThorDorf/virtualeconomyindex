using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Features.Validation.Counter;

/// <summary>Checks the registry at start: keys, arm and event names are lower case with hyphens and at most 40 characters (the column width).</summary>
public sealed partial class ValidationOptionsValidator : IValidateOptions<ValidationOptions>
{
    public const int MaximumKeyLength = 40;

    public static bool IsValidKey(string? value) =>
        !string.IsNullOrEmpty(value) && value.Length <= MaximumKeyLength && KeyPattern().IsMatch(value);

    public ValidateOptionsResult Validate(string? name, ValidationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var failures = new List<string>();
        foreach (var (experimentKey, experiment) in options.Experiments)
        {
            var prefix = $"{ValidationOptions.SectionName}:Experiments:{experimentKey}";
            if (!IsValidKey(experimentKey))
            {
                failures.Add($"{prefix}: the experiment key must be lower case letters, digits and hyphens, at most {MaximumKeyLength} characters.");
            }

            if (experiment.EndsOn < experiment.StartsOn)
            {
                failures.Add($"{prefix}: EndsOn is before StartsOn.");
            }

            if (experiment.Arms.Count == 0)
            {
                failures.Add($"{prefix}: Arms is empty.");
            }

            foreach (var arm in experiment.Arms)
            {
                if (!IsValidKey(arm.Name))
                {
                    failures.Add($"{prefix}: the arm name '{arm.Name}' is not valid.");
                }

                if (!(arm.Weight > 0) || double.IsInfinity(arm.Weight))
                {
                    failures.Add($"{prefix}: the weight of arm '{arm.Name}' must be above zero.");
                }
            }

            if (experiment.Arms.Select(arm => arm.Name).Distinct(StringComparer.Ordinal).Count() != experiment.Arms.Count)
            {
                failures.Add($"{prefix}: an arm name is used twice.");
            }

            if (experiment.Events.Count == 0)
            {
                failures.Add($"{prefix}: Events is empty.");
            }

            foreach (var eventName in experiment.Events.Where(eventName => !IsValidKey(eventName)))
            {
                failures.Add($"{prefix}: the event name '{eventName}' is not valid.");
            }
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex KeyPattern();
}
