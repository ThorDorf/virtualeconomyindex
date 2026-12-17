using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Features.RateLimiting;

/// <summary>Fails the start when a name of <see cref="RateLimitingPolicyNames"/> has no valid <c>RateLimiting:&lt;Name&gt;</c> entry.</summary>
public sealed class RateLimitingOptionsValidator : IValidateOptions<RateLimitingOptions>
{
    public ValidateOptionsResult Validate(string? name, RateLimitingOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var failures = new List<string>();
        foreach (var limiterName in RateLimitingPolicyNames.All)
        {
            if (!options.Limiters.TryGetValue(limiterName, out var definition))
            {
                failures.Add($"{RateLimitingOptions.SectionName}:{limiterName} is missing.");
                continue;
            }

            var results = new List<ValidationResult>();
            if (!Validator.TryValidateObject(definition, new ValidationContext(definition), results, validateAllProperties: true))
            {
                failures.AddRange(results.Select(result => $"{RateLimitingOptions.SectionName}:{limiterName}: {result.ErrorMessage}"));
            }
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
