using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Seo.Caching.Policies;

/// <summary>The <c>Caching</c> section as far as the policies are concerned; defaults are in <c>Configuration/Web.SeoCaching.json</c>.</summary>
public sealed class CachingOptions
{
    public const string SectionName = "Caching";

    public Dictionary<string, CachePolicyOptions> Policies { get; set; } = new(StringComparer.Ordinal);
}

/// <summary>Fails start when a name in <see cref="OutputCachePolicyNames"/> has no entry or an entry is out of range.</summary>
public sealed class CachingOptionsValidator : IValidateOptions<CachingOptions>
{
    public ValidateOptionsResult Validate(string? name, CachingOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var failures = new List<string>();
        foreach (var policyName in OutputCachePolicyNames.All)
        {
            if (!options.Policies.TryGetValue(policyName, out var policy) || policy is null)
            {
                failures.Add($"Caching:Policies:{policyName} is missing.");
                continue;
            }

            var results = new List<ValidationResult>();
            if (!Validator.TryValidateObject(policy, new ValidationContext(policy), results, validateAllProperties: true))
            {
                failures.AddRange(results.Select(result => $"Caching:Policies:{policyName}: {result.ErrorMessage}"));
            }
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
