using System.Text;
using VirtualEconomyIndex.Web.Components.HeadScript;

namespace VirtualEconomyIndex.Web.Features.SecurityHeaders;

/// <summary>
/// Builds the content security policy of architecture section 3.8, without any Cloudflare source (decision HOST-2):
/// no inline style, no nonces, inline scripts only by hash. The hash of the theme head script
/// (<see cref="ThemeHeadScript.ContentSecurityPolicyHash"/>) is always in <c>script-src</c>, computed from the script itself,
/// so it can never go stale; <c>Security:ContentSecurityPolicy:ScriptHashes</c> adds any further hashes.
/// </summary>
public static class ContentSecurityPolicyBuilder
{
    private const string Self = "'self'";

    public static string Build(SecurityHeadersOptions options, bool advertisingEnabled)
    {
        ArgumentNullException.ThrowIfNull(options);

        var sources = options.ContentSecurityPolicy;
        var additional = advertisingEnabled ? sources : new ContentSecurityPolicySourcesOptions();
        var scriptHashes = sources.ScriptHashes.Prepend(ThemeHeadScript.ContentSecurityPolicyHash).Select(hash => "'" + hash.Trim('\'') + "'");

        var policy = new StringBuilder();
        AppendDirective(policy, "default-src", [Self]);
        AppendDirective(policy, "script-src", [Self, .. scriptHashes, .. additional.AdditionalScriptSources]);
        AppendDirective(policy, "style-src", [Self, .. additional.AdditionalStyleSources]);
        AppendDirective(policy, "img-src", [Self, "data:", .. options.ImageSources, .. additional.AdditionalImageSources]);
        AppendDirective(policy, "font-src", [Self, .. additional.AdditionalFontSources]);
        AppendDirective(policy, "connect-src", [Self, .. additional.AdditionalConnectSources]);
        if (additional.AdditionalFrameSources.Count > 0)
        {
            AppendDirective(policy, "frame-src", [Self, .. additional.AdditionalFrameSources]);
        }

        AppendDirective(policy, "frame-ancestors", ["'none'"]);
        AppendDirective(policy, "base-uri", [Self]);
        AppendDirective(policy, "form-action", [Self]);
        return policy.ToString();
    }

    private static void AppendDirective(StringBuilder policy, string name, IEnumerable<string> sources)
    {
        if (policy.Length > 0)
        {
            policy.Append("; ");
        }

        policy.Append(name);
        foreach (var source in sources.Where(source => !string.IsNullOrWhiteSpace(source)).Select(source => source.Trim()).Distinct(StringComparer.Ordinal))
        {
            policy.Append(' ').Append(source);
        }
    }
}
