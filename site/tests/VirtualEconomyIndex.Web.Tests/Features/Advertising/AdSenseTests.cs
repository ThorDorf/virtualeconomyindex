using Microsoft.AspNetCore.Mvc.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Features.Advertising;

/// <summary>What a page holds for Google AdSense: nothing as shipped, the ownership tag once there is an account, the script only when switched on.</summary>
public sealed class AdSenseTests
{
    private const string OwnershipTag = "<meta name=\"google-adsense-account\" content=\"ca-pub-0000000000000000\">";

    private static readonly Dictionary<string, string?> Account = new() { ["Advertising:Networks:AdSense:PublisherIdentifier"] = "pub-0000000000000000" };

    private static readonly Dictionary<string, string?> SwitchedOn = new(Account)
    {
        ["Advertising:Enabled"] = "true",
        ["Advertising:Network"] = "AdSense",
        ["Advertising:Networks:AdSense:AdUnitIdentifier"] = "1234567890",
    };

    [Fact]
    public async Task As_shipped_there_is_no_trace_of_AdSense()
    {
        var (html, policy) = await GetAsync("/about/", []);

        Assert.DoesNotContain("adsense", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("unsafe", policy, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_account_alone_adds_the_ownership_tag_and_loads_nothing()
    {
        var (html, policy) = await GetAsync("/does-not-exist/", Account);

        Assert.Contains(OwnershipTag, html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-advertising=", html, StringComparison.Ordinal);
        Assert.DoesNotContain("unsafe", policy, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/does-not-exist/", true)]
    [InlineData("/legal/privacy/", false)]
    [InlineData("/account/does-not-exist/", false)]
    public async Task The_script_and_its_wide_security_policy_stay_off_pages_without_advertising(string path, bool expected)
    {
        var (html, policy) = await GetAsync(path, SwitchedOn);

        Assert.Equal(expected, html.Contains("data-advertising=\"ca-pub-0000000000000000\"", StringComparison.Ordinal));
        Assert.Equal(expected, html.Contains("/scripts/advertising.", StringComparison.Ordinal));
        Assert.Equal(expected, policy.Contains("script-src 'self' 'unsafe-inline' 'unsafe-eval' https:", StringComparison.Ordinal));
        Assert.Equal(!expected, policy.Contains("'sha256-", StringComparison.Ordinal));
    }

    private static async Task<(string Html, string Policy)> GetAsync(string path, Dictionary<string, string?> settings)
    {
        using var factory = new HostingWebApplicationFactory(additionalSettings: settings);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var response = await client.GetAsync(path);
        return (await response.Content.ReadAsStringAsync(), string.Join(' ', response.Headers.GetValues("Content-Security-Policy")));
    }
}
