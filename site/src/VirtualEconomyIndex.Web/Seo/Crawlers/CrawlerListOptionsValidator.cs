using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Seo.Crawlers;

/// <summary>
/// Checks each crawler of <see cref="CrawlerListOptions"/>: a user-agent token, at least one host name suffix for
/// <see cref="CrawlerVerificationMethod.ReverseDns"/> and an absolute HTTPS address for
/// <see cref="CrawlerVerificationMethod.AddressRanges"/>.
/// </summary>
public sealed class CrawlerListOptionsValidator : IValidateOptions<CrawlerListOptions>
{
    public ValidateOptionsResult Validate(string? name, CrawlerListOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var failures = new List<string>();
        foreach (var (crawlerName, definition) in options.Crawlers.OrderBy(crawler => crawler.Key, StringComparer.Ordinal))
        {
            if (definition is null)
            {
                failures.Add($"CrawlerLogs:Crawlers:{crawlerName} has no values.");
                continue;
            }

            var results = new List<ValidationResult>();
            if (!Validator.TryValidateObject(definition, new ValidationContext(definition), results, validateAllProperties: true))
            {
                failures.AddRange(results.Select(result => $"CrawlerLogs:Crawlers:{crawlerName}: {result.ErrorMessage}"));
            }

            if (definition.VerificationMethod == CrawlerVerificationMethod.ReverseDns
                && !definition.HostNameSuffixes.Any(suffix => !string.IsNullOrWhiteSpace(suffix)))
            {
                failures.Add($"CrawlerLogs:Crawlers:{crawlerName} uses ReverseDns and needs at least one HostNameSuffixes entry.");
            }

            if (definition.VerificationMethod == CrawlerVerificationMethod.AddressRanges
                && (!Uri.TryCreate(definition.AddressRangesUrl, UriKind.Absolute, out var address) || address.Scheme != Uri.UriSchemeHttps))
            {
                failures.Add($"CrawlerLogs:Crawlers:{crawlerName} uses AddressRanges and needs an absolute HTTPS AddressRangesUrl.");
            }
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
