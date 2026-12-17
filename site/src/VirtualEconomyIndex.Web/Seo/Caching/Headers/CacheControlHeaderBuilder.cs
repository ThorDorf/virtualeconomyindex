using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Caching.Policies;

namespace VirtualEconomyIndex.Web.Seo.Caching.Headers;

/// <summary>Builds <c>Cache-Control</c> values from <c>Caching:Policies:&lt;Name&gt;</c> (<see cref="CachingOptions"/>).</summary>
public sealed class CacheControlHeaderBuilder : ICacheControlHeaderBuilder
{
    /// <summary>Every response that is not a public page with a policy: account, owner, search, outbound links.</summary>
    public const string PrivateNoStore = "private, no-store";

    /// <summary>A 404 response (architecture section 3.3).</summary>
    public const string NotFound = "public, s-maxage=60";

    private readonly IOptions<CachingOptions> options;

    public CacheControlHeaderBuilder(IOptions<CachingOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        this.options = options;
    }

    public string Build(string policyName)
    {
        ArgumentException.ThrowIfNullOrEmpty(policyName);

        if (!options.Value.Policies.TryGetValue(policyName, out var policy) || policy is null)
        {
            throw new ArgumentException($"Caching:Policies:{policyName} is not configured.", nameof(policyName));
        }

        var value = string.Create(
            CultureInfo.InvariantCulture,
            $"public, max-age={policy.BrowserMaximumAgeSeconds}, s-maxage={policy.SharedMaximumAgeSeconds}");
        if (policy.StaleWhileRevalidateSeconds > 0)
        {
            value += string.Create(CultureInfo.InvariantCulture, $", stale-while-revalidate={policy.StaleWhileRevalidateSeconds}");
        }

        return value;
    }
}
