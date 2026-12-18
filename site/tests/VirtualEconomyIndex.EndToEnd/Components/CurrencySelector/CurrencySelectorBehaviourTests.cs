using Microsoft.Playwright;
using VirtualEconomyIndex.EndToEnd.Visual;

namespace VirtualEconomyIndex.EndToEnd.Components.CurrencySelector;

[Collection(StyleGuideSiteCollection.Name)]
[Trait("Category", "EndToEnd")]
public sealed class CurrencySelectorBehaviourTests(StyleGuideSiteFixture site)
{
    private const string Path = "/style-guide/currency-selector/";
    private const string RatesPattern = "**/data/exchange-rates.json";
    private const string Rates = """{ "base": "USD", "rates": { "EUR": 0.5, "PLN": 4 } }""";
    private const string CookieName = "display-currency";
    private const string Block = "[data-style-guide-case='currency-selector--closed'] .currency-selector";
    private const string Trigger = Block + " summary";
    private const string Prices = "[data-style-guide-case='currency-selector--converted'] data[data-currency-amount]";

    private static async Task<IPage> OpenPageAsync(IBrowserContext context, string ratesBody = Rates, int status = 200)
    {
        var page = await context.NewPageAsync();
        await page.RouteAsync(RatesPattern, route => route.FulfillAsync(new RouteFulfillOptions
        {
            Status = status,
            ContentType = "application/json",
            Body = ratesBody,
        }));
        await page.GotoAsync(Path);
        await page.Locator(Block + "[data-ready]").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Attached });
        return page;
    }

    private static async Task ChooseAsync(IPage page, string code)
    {
        if (!await page.Locator(Block + " details").EvaluateAsync<bool>("details => details.open"))
        {
            await page.Locator(Trigger).ClickAsync();
        }

        await page.Locator(Block + $" [data-currency='{code}']").ClickAsync();
    }

    private static async Task<IReadOnlyList<string>> PriceTextsAsync(IPage page) =>
        await page.Locator(Prices).AllTextContentsAsync();

    private static async Task<float[]> PriceWidthsAsync(IPage page)
    {
        var widths = new List<float>();
        foreach (var price in await page.Locator(Prices).AllAsync())
        {
            widths.Add((await price.BoundingBoxAsync())!.Width);
        }

        return [.. widths];
    }

    private static async Task<string?> CookieValueAsync(IBrowserContext context) =>
        (await context.CookiesAsync()).FirstOrDefault(cookie => cookie.Name == CookieName)?.Value;

    [Fact]
    public async Task Choosing_euro_converts_every_price_and_sets_the_cookie_without_a_reload()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await OpenPageAsync(context);
        await page.EvaluateAsync("() => { window.currencyMarker = 'kept'; }");

        await ChooseAsync(page, "EUR");
        await page.Locator(Prices + "[title]").First.WaitForAsync();

        Assert.Equal(["€15.60", "€602.25"], await PriceTextsAsync(page));
        Assert.Equal("$31.20", await page.Locator(Prices).First.GetAttributeAsync("title"));
        Assert.Equal("$1,204.50", await page.Locator(Prices).Nth(1).GetAttributeAsync("title"));
        Assert.Equal("31.20", await page.Locator(Prices).First.GetAttributeAsync("data-currency-amount"));
        Assert.Equal("EUR", await CookieValueAsync(context));
        Assert.Equal("EUR", await page.Locator(Block + " .currency-selector__current").TextContentAsync());
        Assert.Equal("true", await page.Locator(Block + " [data-currency='EUR']").GetAttributeAsync("aria-pressed"));
        Assert.Equal("false", await page.Locator(Block + " [data-currency='USD']").GetAttributeAsync("aria-pressed"));
        Assert.Equal("kept", await page.EvaluateAsync<string>("() => window.currencyMarker"));
    }

    [Fact]
    public async Task Choosing_zloty_writes_the_symbol_after_the_amount_with_the_decimals_of_the_magnitude()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await OpenPageAsync(context);

        await ChooseAsync(page, "PLN");
        await page.Locator(Prices + "[title]").First.WaitForAsync();

        Assert.Equal(["124.80 zł", "4,818.00 zł"], await PriceTextsAsync(page));
        Assert.Equal("PLN", await CookieValueAsync(context));
    }

    [Fact]
    public async Task Converted_prices_keep_their_width_and_never_shrink()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await OpenPageAsync(context);
        var before = await PriceWidthsAsync(page);

        await ChooseAsync(page, "EUR");
        await page.Locator(Prices + "[title]").First.WaitForAsync();
        var after = await PriceWidthsAsync(page);

        // "€602.25" is shorter than "$1,204.50": the minimum width holds the width of the dollar text.
        Assert.InRange(Math.Abs(after[1] - before[1]), 0, 0.5);
        Assert.True(after[0] >= before[0] - 0.5, $"The first price shrank from {before[0]} to {after[0]}.");
    }

    [Fact]
    public async Task The_conversion_note_appears_once_after_the_first_converted_price_and_goes_with_the_conversion()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await OpenPageAsync(context);
        var notes = page.Locator("[data-currency-note]");

        Assert.Equal(0, await notes.CountAsync());

        await ChooseAsync(page, "EUR");
        await notes.First.WaitForAsync();

        Assert.Equal(1, await notes.CountAsync());
        Assert.True(await notes.First.IsVisibleAsync());
        Assert.Equal("Converted from US dollars at today's European Central Bank rate.", (await notes.First.TextContentAsync())?.Trim());
        Assert.True(await page.Locator(Prices).First.EvaluateAsync<bool>("price => price.nextElementSibling?.hasAttribute('data-currency-note') === true"));

        await ChooseAsync(page, "USD");
        await page.Locator("[data-currency-note]").First.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });
    }

    [Fact]
    public async Task Choosing_dollars_again_restores_the_text_and_removes_title_and_minimum_width()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await OpenPageAsync(context);
        var before = await PriceWidthsAsync(page);
        await ChooseAsync(page, "EUR");
        await page.Locator(Prices + "[title]").First.WaitForAsync();

        await ChooseAsync(page, "USD");
        await page.Locator(Prices + "[title]").First.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached });

        Assert.Equal(["$31.20", "$1,204.50"], await PriceTextsAsync(page));
        Assert.Null(await page.Locator(Prices).First.GetAttributeAsync("title"));
        Assert.Null(await page.Locator(Prices).First.GetAttributeAsync("style"));
        Assert.Equal("USD", await CookieValueAsync(context));
        Assert.Equal("USD", await page.Locator(Block + " .currency-selector__current").TextContentAsync());
        Assert.Equal(before, await PriceWidthsAsync(page));
    }

    [Fact]
    public async Task A_stored_choice_converts_on_load_and_exactly_one_button_is_pressed()
    {
        var cookies = new Dictionary<string, string> { [CookieName] = "EUR" };
        await using var context = await site.NewContextAsync(cookies: cookies, bypassContentSecurityPolicy: true);
        var page = await OpenPageAsync(context);

        Assert.Equal(["€15.60", "€602.25"], await PriceTextsAsync(page));
        Assert.Equal("EUR", await page.Locator(Block + " .currency-selector__current").TextContentAsync());
        var pressed = page.Locator(Block + " [data-currency][aria-pressed='true']");
        Assert.Equal(1, await pressed.CountAsync());
        Assert.Equal("EUR", await pressed.GetAttributeAsync("data-currency"));
    }

    [Fact]
    public async Task With_dollars_stored_nothing_is_requested_and_nothing_changes()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var requests = 0;
        var page = await context.NewPageAsync();
        await page.RouteAsync(RatesPattern, route =>
        {
            requests++;
            return route.FulfillAsync(new RouteFulfillOptions { Status = 200, Body = Rates });
        });
        await page.GotoAsync(Path);
        await page.Locator(Block + "[data-ready]").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Attached });

        Assert.Equal(0, requests);
        Assert.Equal(["$31.20", "$1,204.50"], await PriceTextsAsync(page));
        Assert.Equal("true", await page.Locator(Block + " [data-currency='USD']").GetAttributeAsync("aria-pressed"));
    }

    [Theory]
    [InlineData(500, "not json")]
    [InlineData(200, """{ "base": "USD", "rates": {} }""")]
    [InlineData(200, """{ "base": "EUR", "rates": { "EUR": 0.5 } }""")]
    public async Task A_failed_or_unusable_rates_response_leaves_dollars_and_the_control_ready(int status, string body)
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await OpenPageAsync(context, body, status);

        await ChooseAsync(page, "EUR");
        await page.Locator(Block + " [data-currency='USD'][aria-pressed='true']").WaitForAsync();

        Assert.Equal(["$31.20", "$1,204.50"], await PriceTextsAsync(page));
        Assert.Equal(0, await page.Locator("[data-currency-note]").CountAsync());
        Assert.Equal("USD", await page.Locator(Block + " .currency-selector__current").TextContentAsync());
        Assert.True(await page.Locator(Block).IsVisibleAsync());
    }

    [Fact]
    public async Task A_request_that_cannot_be_made_leaves_dollars()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await context.NewPageAsync();
        await page.RouteAsync(RatesPattern, route => route.AbortAsync());
        await page.GotoAsync(Path);
        await page.Locator(Block + "[data-ready]").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Attached });

        await ChooseAsync(page, "EUR");
        await page.Locator(Block + " [data-currency='USD'][aria-pressed='true']").WaitForAsync();

        Assert.Equal(["$31.20", "$1,204.50"], await PriceTextsAsync(page));
    }

    [Fact]
    public async Task The_menu_works_with_the_keyboard()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await OpenPageAsync(context);

        await page.Locator(Trigger).FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        Assert.True(await page.Locator(Block + " details").EvaluateAsync<bool>("details => details.open"));

        await page.Keyboard.PressAsync("Escape");
        Assert.False(await page.Locator(Block + " details").EvaluateAsync<bool>("details => details.open"));

        await page.Keyboard.PressAsync("Enter");
        await page.Keyboard.PressAsync("Tab");
        await page.Keyboard.PressAsync("Tab");
        await page.Keyboard.PressAsync("Enter");
        await page.Locator(Prices + "[title]").First.WaitForAsync();

        Assert.Equal(["€15.60", "€602.25"], await PriceTextsAsync(page));
    }

    [Fact]
    public async Task Without_JavaScript_the_control_is_not_visible_and_prices_stay_in_dollars()
    {
        var cookies = new Dictionary<string, string> { [CookieName] = "EUR" };
        await using var context = await site.NewContextAsync(javaScriptEnabled: false, cookies: cookies, bypassContentSecurityPolicy: true);
        var page = await context.NewPageAsync();
        await page.GotoAsync(Path);

        Assert.False(await page.Locator(Block).IsVisibleAsync());
        Assert.Equal(["$31.20", "$1,204.50"], await PriceTextsAsync(page));
    }
}
