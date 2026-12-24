using System.Text;

namespace VirtualEconomyIndex.Web.Features.SecurityHeaders;

/// <summary>
/// Builds the content security policy of architecture section 3.8, without any Cloudflare source (decision HOST-2):
/// no inline style, no nonces, inline scripts only by hash.
/// </summary>
public static class ContentSecurityPolicyBuilder
{
    private const string Self = "'self'";
    private const string UnsafeInline = "'unsafe-inline'";

    public static string Build(SecurityHeadersOptions options, bool advertisingEnabled, bool analyticsEnabled = false, bool mayBeFramed = false)
    {
        ArgumentNullException.ThrowIfNull(options);

        var sources = options.ContentSecurityPolicy;
        var additional = advertisingEnabled ? sources : new ContentSecurityPolicySourcesOptions();
        var analytics = analyticsEnabled ? sources : new ContentSecurityPolicySourcesOptions();

        // A browser ignores 'unsafe-inline' next to a hash, so the hashes give way to it.
        var scriptHashes = additional.AdditionalScriptSources.Contains(UnsafeInline)
            ? []
            : sources.ScriptHashes.Select(hash => "'" + hash.Trim('\'') + "'");

        var policy = new StringBuilder();
        AppendDirective(policy, "default-src", [Self]);
        AppendDirective(policy, "script-src", [Self, .. scriptHashes, .. additional.AdditionalScriptSources, .. analytics.AnalyticsScriptSources]);
        AppendDirective(policy, "style-src", [Self, .. additional.AdditionalStyleSources]);
        AppendDirective(policy, "img-src", [Self, "data:", .. options.ImageSources, .. additional.AdditionalImageSources, .. analytics.AnalyticsImageSources]);
        AppendDirective(policy, "font-src", [Self, .. additional.AdditionalFontSources]);
        AppendDirective(policy, "connect-src", [Self, .. additional.AdditionalConnectSources, .. analytics.AnalyticsConnectSources]);
        if (additional.AdditionalFrameSources.Count > 0)
        {
            AppendDirective(policy, "frame-src", [Self, .. additional.AdditionalFrameSources]);
        }

        AppendDirective(policy, "frame-ancestors", mayBeFramed ? options.Frames.Ancestors : ["'none'"]);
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
