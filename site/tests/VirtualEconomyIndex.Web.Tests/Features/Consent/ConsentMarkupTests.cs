using System.Text.RegularExpressions;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Consent;
using VirtualEconomyIndex.Web.Features.Consent.GoogleAnalytics;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Features.Consent;

/// <summary>The cookie choice and the Google Analytics loader as the shared layout renders them (decisions HOST-7 and MON-6).</summary>
public sealed class ConsentMarkupTests
{
    [Fact]
    public async Task The_choice_is_hidden_until_the_script_shows_it_and_has_two_equal_buttons()
    {
        var (document, _) = await LoadAsync("/does-not-exist/");

        var banner = document.QuerySelector("#consent-banner > section")!;
        Assert.True(banner.HasAttribute("hidden"));
        var buttons = banner.QuerySelectorAll("button").ToList();
        Assert.Equal(["declined", "accepted"], buttons.Select(button => button.GetAttribute("data-consent-choice")));
        Assert.Equal(buttons[0].ClassName, buttons[1].ClassName);
        Assert.NotNull(document.QuerySelector("[data-consent-settings]"));
    }

    [Fact]
    public async Task The_page_names_the_stream_but_requests_nothing_from_Google()
    {
        var (document, policy) = await LoadAsync("/does-not-exist/");

        Assert.Equal("G-BFJH6QQPWR", document.QuerySelector("[data-google-analytics]")!.GetAttribute("data-google-analytics"));
        Assert.All(document.Scripts, script => Assert.DoesNotContain("google", new Uri(new Uri("https://site.example"), script.Source ?? "/").Host, StringComparison.Ordinal));
        var scripts = document.Scripts.Select(script => Regex.Match(script.Source ?? string.Empty, "/scripts/(.+?)\\.js").Groups[1].Value).ToList();
        Assert.InRange(scripts.IndexOf("consent"), 0, scripts.IndexOf("google-analytics"));
        Assert.Contains("https://www.googletagmanager.com", Directive(policy, "script-src"), StringComparison.Ordinal);
        Assert.Contains("https://*.google-analytics.com", Directive(policy, "connect-src"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Analytics:GoogleAnalyticsEnabled")]
    [InlineData("Consent:Enabled")]
    public async Task Without_analytics_or_without_a_choice_the_tag_is_not_on_the_page(string switchedOff)
    {
        var (document, _) = await LoadAsync("/does-not-exist/", (switchedOff, "false"));

        Assert.Null(document.QuerySelector("[data-google-analytics]"));
        Assert.DoesNotContain(document.Scripts, script => script.Source?.Contains("google", StringComparison.Ordinal) == true);
    }

    [Fact]
    public async Task With_analytics_off_the_security_policy_names_no_Google_address()
    {
        var (_, policy) = await LoadAsync("/does-not-exist/", ("Analytics:GoogleAnalyticsEnabled", "false"));

        Assert.DoesNotContain("google", policy, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/owner/status/", false, false)]
    [InlineData("/owner/status", false, false)]
    [InlineData("/account/", true, true)]
    [InlineData("/legal/cookies/", true, true)]
    [InlineData("/pricing/", true, true)]
    [InlineData("/search/", true, true)]
    [InlineData("/", true, true)]
    [InlineData("/cs2/", true, true)]
    public void The_tag_is_on_every_page_a_visitor_can_open_but_not_on_the_owner_pages(string path, bool choiceShown, bool analyticsAllowed)
    {
        using var factory = new HostingWebApplicationFactory();

        Assert.Equal(choiceShown, factory.Services.GetRequiredService<IOptions<ConsentOptions>>().Value.AppliesTo(path));
        Assert.Equal(analyticsAllowed, factory.Services.GetRequiredService<IOptions<GoogleAnalyticsOptions>>().Value.AppliesTo(path));
    }

    [Fact]
    public async Task A_page_without_the_choice_has_no_settings_button_either()
    {
        var (document, _) = await LoadAsync("/owner/does-not-exist/");

        Assert.Null(document.QuerySelector("[data-consent-banner]"));
        Assert.Null(document.QuerySelector("[data-consent-settings]"));
    }

    private static string Directive(string policy, string name) =>
        policy.Split("; ").Single(directive => directive.StartsWith(name + " ", StringComparison.Ordinal));

    private static async Task<(IHtmlDocument Document, string Policy)> LoadAsync(string path, params (string Key, string Value)[] settings)
    {
        using var factory = new HostingWebApplicationFactory(additionalSettings: settings.ToDictionary(setting => setting.Key, setting => (string?)setting.Value));
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(path);
        var document = await new HtmlParser().ParseDocumentAsync(await response.Content.ReadAsStringAsync());
        return (document, response.Headers.GetValues("Content-Security-Policy").Single());
    }
}
