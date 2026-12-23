using System.Collections.Concurrent;
using Microsoft.Playwright;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Consent;

/// <summary>Nothing reaches Google before the visitor accepts, and declining later stops it (decisions HOST-7 and MON-6).</summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class ConsentBehaviourTests(SiteFixture site)
{
    private const string Banner = "[data-consent-banner]";
    private const string Accept = "[data-consent-choice='accepted']";
    private const string Decline = "[data-consent-choice='declined']";

    [Fact]
    public async Task Declining_hides_the_choice_for_good_and_loads_nothing_from_Google()
    {
        var (page, requests) = await OpenAsync("/");
        await Assertions.Expect(page.Locator(Banner)).ToBeVisibleAsync();

        await page.Locator(Decline).ClickAsync();
        await Assertions.Expect(page.Locator(Banner)).ToBeHiddenAsync();
        await page.ReloadAsync(new PageReloadOptions { WaitUntil = WaitUntilState.NetworkIdle });

        await Assertions.Expect(page.Locator(Banner)).ToBeHiddenAsync();
        Assert.Empty(requests);
    }

    [Fact]
    public async Task Accepting_loads_the_tag_once_and_sends_an_address_without_the_query()
    {
        var (page, requests) = await OpenAsync("/?key=secret&utm_source=newsletter");
        Assert.Empty(requests);

        await page.RunAndWaitForRequestAsync(() => page.Locator(Accept).ClickAsync(), "https://www.googletagmanager.com/**");

        Assert.Equal("https://www.googletagmanager.com/gtag/js?id=G-BFJH6QQPWR", Assert.Single(requests));
        var queue = await page.EvaluateAsync<string>("() => JSON.stringify(window.dataLayer.map((entry) => [...entry]))");
        Assert.DoesNotContain("secret", queue, StringComparison.Ordinal);
        Assert.Contains("/?utm_source=newsletter\"", queue, StringComparison.Ordinal);
        Assert.Contains("\"ad_storage\":\"denied\"", queue, StringComparison.Ordinal);
        Assert.Contains("\"analytics_storage\":\"granted\"", queue, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_search_page_is_counted_without_what_the_visitor_typed()
    {
        var (page, _) = await OpenAsync("/search/?q=mysecretword");

        await page.RunAndWaitForRequestAsync(() => page.Locator(Accept).ClickAsync(), "https://www.googletagmanager.com/**");

        var queue = await page.EvaluateAsync<string>("() => JSON.stringify(window.dataLayer.map((entry) => [...entry]))");
        Assert.DoesNotContain("mysecretword", queue, StringComparison.Ordinal);
        Assert.Contains("/search/\"", queue, StringComparison.Ordinal);
        Assert.Contains("\"page_title\":\"Search\"", queue, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_page_and_cookie_settings_are_set_before_the_tag_is_configured()
    {
        var (page, _) = await OpenAsync("/");
        await page.Locator(Accept).ClickAsync();

        // The live tag ignores these values as parameters of "config" and then sends the full address.
        var commands = await page.EvaluateAsync<string[]>("() => window.dataLayer.map((entry) => `${entry[0]}:${Object.keys(entry[1]).includes('page_location')}:${entry.length}`)");
        Assert.Equal(["consent:false:3", "set:true:2", "js:false:2", "config:false:2"], commands);
    }

    [Fact]
    public async Task Declining_after_accepting_stops_the_tag_and_deletes_its_cookies()
    {
        var (page, _) = await OpenAsync("/");
        await page.Locator(Accept).ClickAsync();
        await page.EvaluateAsync("() => { document.cookie = '_ga=GA1.1.1.1;path=/'; document.cookie = '_ga_BFJH6QQPWR=GS2.1;path=/'; }");

        await page.Locator("[data-consent-settings]").ClickAsync();
        await Assertions.Expect(page.Locator(Banner)).ToBeVisibleAsync();
        await page.Locator(Decline).ClickAsync();

        Assert.True(await page.EvaluateAsync<bool>("() => window['ga-disable-G-BFJH6QQPWR']"));
        Assert.DoesNotContain(await page.Context.CookiesAsync(), cookie => cookie.Name.StartsWith("_ga", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Declining_on_the_cookie_page_deletes_the_cookies_and_returns_the_focus()
    {
        var (page, _) = await OpenAsync("/");
        await page.Locator(Accept).ClickAsync();
        await page.EvaluateAsync("() => { document.cookie = '_ga=GA1.1.1.1;path=/'; }");
        await page.GotoAsync("/legal/cookies/");

        await page.Locator("[data-consent-settings]").ClickAsync();
        await page.Locator(Decline).ClickAsync();

        Assert.DoesNotContain(await page.Context.CookiesAsync(), cookie => cookie.Name == "_ga");
        await Assertions.Expect(page.Locator("[data-consent-settings]")).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Declining_in_one_tab_stops_the_tag_in_another()
    {
        var (first, _) = await OpenAsync("/");
        await first.Locator(Accept).ClickAsync();
        await first.Context.AddCookiesAsync([new Cookie { Name = "cookie-choice", Value = "declined.1.2026-12-22", Url = site.BaseAddress.ToString() }]);

        await first.EvaluateAsync("() => document.dispatchEvent(new Event('visibilitychange'))");

        Assert.True(await first.EvaluateAsync<bool>("() => window['ga-disable-G-BFJH6QQPWR']"));
    }

    [Fact]
    public async Task Without_JavaScript_the_choice_is_not_shown()
    {
        var page = await site.NewPageAsync(javaScriptEnabled: false, firstVisit: true);
        await page.GotoAsync("/");

        await Assertions.Expect(page.Locator(Banner)).ToBeHiddenAsync();
    }

    private async Task<(IPage Page, ConcurrentQueue<string> GoogleRequests)> OpenAsync(string path)
    {
        var page = await site.NewPageAsync(firstVisit: true);
        var requests = new ConcurrentQueue<string>();
        await page.RouteAsync("https://www.googletagmanager.com/**", async route =>
        {
            requests.Enqueue(route.Request.Url);
            await route.FulfillAsync(new RouteFulfillOptions { ContentType = "text/javascript", Body = string.Empty });
        });
        await page.GotoAsync(path, new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        return (page, requests);
    }
}
