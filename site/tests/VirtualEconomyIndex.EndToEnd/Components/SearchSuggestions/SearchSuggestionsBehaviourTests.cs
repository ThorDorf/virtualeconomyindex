using Microsoft.Playwright;
using VirtualEconomyIndex.EndToEnd.Visual;

namespace VirtualEconomyIndex.EndToEnd.Components.SearchSuggestions;

/// <summary>The suggestions of the search box (task DES-054) with fixed answers from a Playwright route.</summary>
[Collection(StyleGuideSiteCollection.Name)]
[Trait("Category", "EndToEnd")]
public sealed class SearchSuggestionsBehaviourTests(StyleGuideSiteFixture site)
{
    private const string Path = "/style-guide/search-box/";
    private const string Form = "[data-style-guide-case='search-box--default'] form";
    private const string Input = Form + " input";
    private const string Panel = Form + " .search-suggestions";
    private const string Options = Panel + " [role=option]";
    private const string TwoGroups = """
        {"groups":[
          {"type":"items","options":[
            {"name":"AK-47 | <b>Redline</b>","url":"/style-guide/button/","imageUrl":null,"priceText":"$31.20","changeText":"+4.1%","changeDirection":"up"},
            {"name":"AWP | Redline","url":"/style-guide/badge/","imageUrl":"/images/icons.svg","priceText":"$12.00","changeText":null,"changeDirection":null}]},
          {"type":"cases","options":[{"name":"Redline Case","url":"/style-guide/tabs/","imageUrl":null,"priceText":null,"changeText":null,"changeDirection":null}]}]}
        """;

    [Fact]
    public async Task Only_the_small_script_loads_before_the_first_focus()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await context.NewPageAsync();
        var scripts = new List<string>();
        page.Request += (_, request) => scripts.Add(request.Url);
        await page.GotoAsync(Path, new PageGotoOptions { WaitUntil = WaitUntilState.NetworkIdle });

        Assert.Contains(scripts, url => url.Contains("/scripts/search-box.js", StringComparison.Ordinal));
        Assert.DoesNotContain(scripts, url => url.Contains("search-suggestions.js", StringComparison.Ordinal));

        await page.RunAndWaitForRequestAsync(() => page.FocusAsync(Input), request => request.Url.Contains("search-suggestions.js", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_arrow_keys_walk_through_the_options_and_back_to_the_input()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await TypeAsync(context, TwoGroups);

        Assert.Equal(["Items", "Cases"], await page.Locator(Panel + " .search-suggestions__heading").AllInnerTextsAsync());
        Assert.Equal(4, await page.Locator(Options).CountAsync());
        Assert.Contains("AK-47 | <b>Redline</b>", await page.Locator(Options).First.InnerTextAsync(), StringComparison.Ordinal);
        Assert.Equal("See all results for 'redline'", await page.Locator(Options).Last.InnerTextAsync());
        Assert.Equal("true", await page.GetAttributeAsync(Input, "aria-expanded"));
        Assert.Null(await page.GetAttributeAsync(Input, "aria-activedescendant"));

        foreach (var expected in new int?[] { 0, 1, 2, 3, null, 0 })
        {
            await page.Keyboard.PressAsync("ArrowDown");
            await AssertActiveAsync(page, expected);
        }

        await page.Keyboard.PressAsync("ArrowUp");
        await AssertActiveAsync(page, null);
        await page.Keyboard.PressAsync("ArrowUp");
        await AssertActiveAsync(page, 3);
    }

    [Fact]
    public async Task Enter_opens_the_active_option_and_a_click_opens_the_clicked_one()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await TypeAsync(context, TwoGroups);
        await page.Keyboard.PressAsync("ArrowDown");
        await page.Keyboard.PressAsync("Enter");
        await page.WaitForURLAsync("**/style-guide/button/");

        page = await TypeAsync(context, TwoGroups);
        await page.Locator(Options).Nth(2).ClickAsync();
        await page.WaitForURLAsync("**/style-guide/tabs/");
    }

    [Fact]
    public async Task Enter_without_an_active_option_submits_the_form()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await TypeAsync(context, TwoGroups);

        await page.Keyboard.PressAsync("Enter");

        await page.WaitForURLAsync("**/search/?q=redline");
    }

    [Fact]
    public async Task Escape_closes_the_panel_and_keeps_the_text_and_an_arrow_opens_it_again()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await TypeAsync(context, TwoGroups);

        await page.Keyboard.PressAsync("Escape");
        await Assertions.Expect(page.Locator(Panel)).ToBeHiddenAsync();
        Assert.Equal("redline", await page.InputValueAsync(Input));
        Assert.Equal("false", await page.GetAttributeAsync(Input, "aria-expanded"));

        await page.Keyboard.PressAsync("ArrowDown");
        await Assertions.Expect(page.Locator(Panel)).ToBeVisibleAsync();
    }

    [Fact]
    public async Task No_match_says_so_and_an_error_closes_the_panel()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await TypeAsync(context, """{"groups":[]}""", waitForOptions: false);
        await Assertions.Expect(page.Locator(Form + " [role=status]")).ToHaveTextAsync("No matches. Press Enter to search everything.");

        await page.UnrouteAsync("**/search/suggestions.json*");
        var failed = page.WaitForResponseAsync("**/search/suggestions.json*");
        await page.RouteAsync("**/search/suggestions.json*", route => route.FulfillAsync(new RouteFulfillOptions { Status = 500 }));
        await page.Keyboard.TypeAsync("s");
        await failed;
        await Assertions.Expect(page.Locator(Panel)).ToBeHiddenAsync();
    }

    [Fact]
    public async Task A_late_answer_does_not_replace_the_list_of_the_text_in_the_input()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await context.NewPageAsync();
        var late = new TaskCompletionSource();
        await page.RouteAsync("**/search/suggestions.json*", async route =>
        {
            var text = route.Request.Url.Split("q=")[1];
            if (text == "redl")
            {
                await late.Task;
            }

            await route.FulfillAsync(new RouteFulfillOptions { ContentType = "application/json", Body = TwoGroups.Replace("AWP | Redline", "Answer to " + text, StringComparison.Ordinal) });
        });
        await page.GotoAsync(Path);
        await page.FocusAsync(Input);
        await page.Keyboard.TypeAsync("red");
        await page.GetByText("Answer to red", new() { Exact = true }).WaitForAsync();

        await page.RunAndWaitForRequestAsync(() => page.Keyboard.TypeAsync("l"), "**/search/suggestions.json?q=redl");
        await page.Keyboard.PressAsync("Backspace");
        await page.WaitForTimeoutAsync(300);
        late.SetResult();
        await page.WaitForTimeoutAsync(300);

        await Assertions.Expect(page.Locator(Options).Nth(1)).ToContainTextAsync("Answer to red $12.00");
    }

    [Theory]
    [InlineData(390, 370, 380)]
    [InlineData(1100, 414, 418)]
    public async Task The_panel_in_the_header_has_room_for_a_price(int viewportWidth, int minimumWidth, int maximumWidth)
    {
        await using var context = await site.NewContextAsync(viewportWidth, bypassContentSecurityPolicy: true);
        var page = await context.NewPageAsync();
        await page.RouteAsync("**/search/suggestions.json*", route => route.FulfillAsync(new RouteFulfillOptions { ContentType = "application/json", Body = TwoGroups }));
        await page.GotoAsync(Path);
        await page.FocusAsync(".site-header .search-box input");
        await page.Keyboard.TypeAsync("redline");
        await page.Locator(".site-header [role=option]").First.WaitForAsync();

        var box = await page.Locator(".site-header .search-suggestions").BoundingBoxAsync();
        Assert.InRange(box!.Width, minimumWidth, maximumWidth);
        Assert.InRange(box.X, 0, viewportWidth - box.Width);
    }

    [Fact]
    public async Task The_list_comes_back_when_the_input_gets_the_focus_again()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await TypeAsync(context, TwoGroups);

        await page.EvaluateAsync("() => document.activeElement.blur()");
        await Assertions.Expect(page.Locator(Panel)).ToBeHiddenAsync();
        await page.FocusAsync(Input);
        await Assertions.Expect(page.Locator(Panel)).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData("/")]
    [InlineData("Control+k")]
    public async Task A_shortcut_focuses_the_search_box_but_a_slash_can_still_be_typed(string shortcut)
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await context.NewPageAsync();
        await page.GotoAsync(Path);

        await page.Keyboard.PressAsync(shortcut);
        Assert.True(await page.EvaluateAsync<bool>("() => document.activeElement.matches('.search-box input')"));

        await page.Keyboard.TypeAsync("/");
        Assert.EndsWith("/", await page.EvaluateAsync<string>("() => document.activeElement.value"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Without_JavaScript_the_form_submits_to_the_search_page()
    {
        await using var context = await site.NewContextAsync(javaScriptEnabled: false);
        var page = await context.NewPageAsync();
        await page.GotoAsync(Path);

        await page.FillAsync(Input, "redline");
        await page.PressAsync(Input, "Enter");

        await page.WaitForURLAsync("**/search/?q=redline");
    }

    private static async Task<IPage> TypeAsync(IBrowserContext context, string answer, bool waitForOptions = true)
    {
        var page = await context.NewPageAsync();
        await page.RouteAsync("**/search/suggestions.json*", route => route.FulfillAsync(new RouteFulfillOptions { ContentType = "application/json", Body = answer }));
        await page.GotoAsync(Path);
        await page.FocusAsync(Input);
        await page.Keyboard.TypeAsync("redline");
        if (waitForOptions)
        {
            await page.Locator(Options).First.WaitForAsync();
        }

        return page;
    }

    /// <summary>The input keeps the focus and names an existing option, which is the only selected one; or names none.</summary>
    private static async Task AssertActiveAsync(IPage page, int? expected)
    {
        Assert.True(await page.EvaluateAsync<bool>("selector => document.activeElement === document.querySelector(selector)", Input));
        var selected = await page.Locator(Options).EvaluateAllAsync<string[]>("options => options.filter(option => option.getAttribute('aria-selected') === 'true').map(option => option.id)");
        var active = await page.GetAttributeAsync(Input, "aria-activedescendant");
        Assert.Equal(expected is null ? [] : [active!], selected);
        Assert.Equal(expected is null, active is null);
        if (expected is { } index)
        {
            Assert.Equal(await page.Locator(Options).Nth(index).GetAttributeAsync("id"), active);
        }
    }
}
