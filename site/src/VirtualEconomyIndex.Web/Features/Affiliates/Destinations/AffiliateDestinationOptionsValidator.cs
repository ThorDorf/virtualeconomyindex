using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Features.Affiliates.Destinations;

/// <summary>Decision POS-5: no affiliate programme may be switched on for a marketplace whose host is a blocked advertiser domain.</summary>
internal sealed class AffiliateDestinationOptionsValidator(IConfiguration configuration) : IValidateOptions<AffiliateDestinationOptions>
{
    public ValidateOptionsResult Validate(string? name, AffiliateDestinationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var blocked = (configuration.GetSection(AffiliateDestinationOptions.BlockedAdvertiserDomainsPath).Get<string[]>() ?? [])
            .Where(domain => !string.IsNullOrWhiteSpace(domain))
            .Select(domain => domain.Trim().TrimStart('.'))
            .ToList();
        var failures = new List<string>();
        foreach (var (connectorName, marketplace) in options.Marketplaces)
        {
            if (!marketplace.AffiliateEnabled)
            {
                continue;
            }

            var hosts = new List<string>(AffiliateDestinationBuilder.AllowedHosts(marketplace, marketplace.WebsiteUrl));
            if (Uri.TryCreate(marketplace.WebsiteUrl, UriKind.Absolute, out var website))
            {
                hosts.Add(website.Host);
            }

            foreach (var host in hosts.Where(candidate => !string.IsNullOrWhiteSpace(candidate)))
            {
                if (blocked.Any(domain => host.Equals(domain, StringComparison.OrdinalIgnoreCase)
                    || host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase)))
                {
                    failures.Add($"{AffiliateDestinationOptions.SectionName}:{connectorName}:AffiliateEnabled is true for the host '{host}', which is listed in {AffiliateDestinationOptions.BlockedAdvertiserDomainsPath}.");
                }
            }
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures.Distinct());
    }
}
