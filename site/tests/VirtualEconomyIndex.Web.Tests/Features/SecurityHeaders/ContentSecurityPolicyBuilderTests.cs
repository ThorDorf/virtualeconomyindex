using VirtualEconomyIndex.Web.Components.HeadScript;
using VirtualEconomyIndex.Web.Features.SecurityHeaders;

namespace VirtualEconomyIndex.Web.Tests.Features.SecurityHeaders;

public sealed class ContentSecurityPolicyBuilderTests
{
    private static readonly string ThemeHash = "'" + ThemeHeadScript.ContentSecurityPolicyHash + "'";

    private static SecurityHeadersOptions CreateOptions()
    {
        var options = new SecurityHeadersOptions();
        options.ImageSources.Add("https://community.akamai.steamstatic.com");
        options.ContentSecurityPolicy.ScriptHashes.Add("sha256-abc=");
        options.ContentSecurityPolicy.AdditionalScriptSources.Add("https://advertising.example");
        options.ContentSecurityPolicy.AdditionalConnectSources.Add("https://consent.example");
        options.ContentSecurityPolicy.AdditionalFrameSources.Add("https://frames.example");
        options.ContentSecurityPolicy.AdditionalImageSources.Add("https://pixels.example");
        return options;
    }

    [Fact]
    public void The_policy_with_advertising_off_has_no_additional_sources()
    {
        var policy = ContentSecurityPolicyBuilder.Build(CreateOptions(), advertisingEnabled: false);

        Assert.Equal(
            "default-src 'self'; script-src 'self' " + ThemeHash + " 'sha256-abc='; style-src 'self'; "
            + "img-src 'self' data: https://community.akamai.steamstatic.com; font-src 'self'; connect-src 'self'; "
            + "frame-ancestors 'none'; base-uri 'self'; form-action 'self'",
            policy);
    }

    [Fact]
    public void The_policy_with_advertising_on_appends_the_additional_sources()
    {
        var policy = ContentSecurityPolicyBuilder.Build(CreateOptions(), advertisingEnabled: true);

        Assert.Equal(
            "default-src 'self'; script-src 'self' " + ThemeHash + " 'sha256-abc=' https://advertising.example; style-src 'self'; "
            + "img-src 'self' data: https://community.akamai.steamstatic.com https://pixels.example; font-src 'self'; "
            + "connect-src 'self' https://consent.example; frame-src 'self' https://frames.example; "
            + "frame-ancestors 'none'; base-uri 'self'; form-action 'self'",
            policy);
    }

    [Fact]
    public void The_policy_has_no_Cloudflare_script_or_connect_source_and_no_inline_style()
    {
        var policy = ContentSecurityPolicyBuilder.Build(new SecurityHeadersOptions(), advertisingEnabled: true);

        Assert.DoesNotContain("cloudflareinsights", policy, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("unsafe-inline", policy, StringComparison.Ordinal);
        Assert.DoesNotContain("nonce-", policy, StringComparison.Ordinal);
    }

    [Fact]
    public void The_policy_always_allows_the_theme_head_script_by_its_hash()
    {
        var policy = ContentSecurityPolicyBuilder.Build(new SecurityHeadersOptions(), advertisingEnabled: false);

        Assert.StartsWith("sha256-", ThemeHeadScript.ContentSecurityPolicyHash, StringComparison.Ordinal);
        Assert.Contains("script-src 'self' " + ThemeHash + ";", policy, StringComparison.Ordinal);
    }
}
