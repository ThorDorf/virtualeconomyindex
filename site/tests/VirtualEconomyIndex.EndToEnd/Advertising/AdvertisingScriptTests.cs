using Microsoft.Playwright;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Advertising;

/// <summary>
/// advertising.js and consent.js together, on a page of our own and with an imitation of Google's script: who asks about cookies, and
/// when a slot asks for an advertisement (decision MON-6).
/// </summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class AdvertisingScriptTests(SiteFixture site)
{
    private const string Page = """
        <!DOCTYPE html><html lang="en"><body>
        <div data-advertising-slot="rail"><div class="advertising-slot__creative" style="width:300px;height:250px"><div data-house-promotion="Methodology" hidden>Our own</div></div></div>
        <section data-consent-banner data-version="1" data-maximum-age-days="365" hidden><button data-consent-choice="declined">Decline</button><button data-consent-choice="accepted">Accept</button></section>
        <button data-consent-settings>Cookie settings</button>
        <div hidden data-advertising="ca-pub-0000000000000000" data-unit="1234567890" data-script-url="https://advertising.example/script.js" data-serve-without-consent="false"></div>
        <script type="module" src="/scripts/consent.js"></script><script type="module" src="/scripts/advertising.js"></script>
        </body></html>
        """;

    // Statistics: 1 is accepted, 2 is declined.
    private const string Google = """
        let listener;
        let statistics = 0;
        window.tell = (gdprApplies, eventStatus, storage, choice) => { statistics = choice; listener({ gdprApplies, eventStatus, purpose: { consents: { 1: storage } } }, true); };
        window.__tcfapi = (command, version, callback) => { listener = callback; };
        window.googlefc.getGoogleConsentModeValues = () => ({ analyticsStoragePurposeConsentStatus: statistics });
        window.googlefc.showRevocationMessage = () => { window.messageOpened = true; };
        window.googlefc.callbackQueue.forEach((entry) => Object.values(entry)[0]());
        window.googlefc.callbackQueue = { push: (entry) => Object.values(entry)[0]() };
        """;

    [Fact]
    public async Task In_Europe_only_Google_asks_and_no_slot_is_filled_before_the_answer()
    {
        var page = await OpenAsync(Google);
        await page.EvaluateAsync("() => tell(true, 'cmpuishown', false, 0)");

        await Assertions.Expect(page.Locator("[data-consent-banner]")).ToBeHiddenAsync();
        await Assertions.Expect(page.Locator("ins")).ToHaveCountAsync(0);

        await page.EvaluateAsync("() => tell(true, 'useractioncomplete', true, 1)");

        await Assertions.Expect(page.Locator("ins[data-ad-client='ca-pub-0000000000000000'][data-ad-slot='1234567890']")).ToHaveCountAsync(1);
        await Assertions.Expect(page.Locator("[data-consent-banner]")).ToBeHiddenAsync();
        Assert.StartsWith("accepted.1.", await ChoiceAsync(page), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Declining_in_the_message_of_Google_leaves_our_own_promotion_and_declines_statistics()
    {
        var page = await OpenAsync(Google);
        await page.EvaluateAsync("() => tell(true, 'useractioncomplete', false, 2)");

        await Assertions.Expect(page.Locator("[data-house-promotion]")).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("ins")).ToHaveCountAsync(0);
        Assert.StartsWith("declined.1.", await ChoiceAsync(page), StringComparison.Ordinal);

        await page.Locator("[data-consent-settings]").ClickAsync();
        Assert.True(await page.EvaluateAsync<bool>("() => window.messageOpened"));
        await Assertions.Expect(page.Locator("[data-consent-banner]")).ToBeHiddenAsync();
    }

    [Fact]
    public async Task A_stored_answer_of_Google_does_not_undo_a_later_choice_made_here_and_withdrawing_stops_the_slots()
    {
        var page = await OpenAsync(Google);
        await page.EvaluateAsync("() => { document.cookie = 'cookie-choice=declined.1.2026-12-23;path=/'; tell(true, 'tcloaded', true, 1); }");
        await Assertions.Expect(page.Locator("ins")).ToHaveCountAsync(1);
        Assert.StartsWith("declined.1.", await ChoiceAsync(page), StringComparison.Ordinal);

        await page.EvaluateAsync("() => { document.querySelector('ins').remove(); tell(true, 'useractioncomplete', false, 2); }");
        await Assertions.Expect(page.Locator("[data-house-promotion]")).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("ins")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task A_first_message_without_a_state_decides_nothing()
    {
        var page = await OpenAsync(Google);
        await page.EvaluateAsync("() => tell(undefined, undefined, undefined, 0)");

        await Assertions.Expect(page.Locator("ins")).ToHaveCountAsync(0);
        await Assertions.Expect(page.Locator("[data-consent-banner]")).ToBeHiddenAsync();
    }

    [Fact]
    public async Task Outside_Europe_our_own_choice_asks_about_statistics_and_an_empty_slot_shows_our_own_promotion()
    {
        var page = await OpenAsync(Google);
        await page.EvaluateAsync("() => tell(false, 'tcloaded', undefined, 3)");

        await Assertions.Expect(page.Locator("[data-consent-banner]")).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("ins")).ToHaveCountAsync(1);
        await page.Locator("[data-consent-choice='declined']").ClickAsync();
        Assert.Equal(1, await page.EvaluateAsync<int>("() => window.adsbygoogle.requestNonPersonalizedAds"));

        await page.EvaluateAsync("() => { document.querySelector('ins').dataset.adStatus = 'unfilled'; }");
        await Assertions.Expect(page.Locator("[data-house-promotion]")).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("ins")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task When_Google_is_blocked_our_own_choice_and_promotion_appear()
    {
        var page = await OpenAsync(null);

        await Assertions.Expect(page.Locator("[data-consent-banner]")).ToBeVisibleAsync();
        await Assertions.Expect(page.Locator("[data-house-promotion]")).ToBeVisibleAsync();
    }

    private static async Task<string> ChoiceAsync(IPage page) =>
        (await page.Context.CookiesAsync()).Single(cookie => cookie.Name == "cookie-choice").Value;

    private async Task<IPage> OpenAsync(string? script)
    {
        var page = await site.NewPageAsync(firstVisit: true);
        await page.RouteAsync("**/advertising-test/", route => route.FulfillAsync(new RouteFulfillOptions { ContentType = "text/html", Body = Page }));
        await page.RouteAsync("https://advertising.example/**", route => script is null
            ? route.AbortAsync()
            : route.FulfillAsync(new RouteFulfillOptions
            {
                ContentType = "text/javascript",
                Headers = new Dictionary<string, string> { ["Access-Control-Allow-Origin"] = "*" },
                Body = script,
            }));
        await page.GotoAsync("/advertising-test/", new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });
        return page;
    }
}
