using Microsoft.Playwright;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Account;

/// <summary>The watchlist without an account: a star in the browser, the list with prices from the server.</summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class WatchlistTests(SiteFixture site)
{
    private const string PagePath = "/account/watchlist/";
    private const string Count = "[data-watchlist-count]";
    private const string FirstCardStar = ".item-card > .watch-star >> nth=0";

    [Fact]
    public async Task A_starred_item_is_on_the_list_and_can_be_taken_off()
    {
        var page = await site.NewPageAsync();
        await page.GotoAsync(PagePath);
        Assert.Null(await StoredAsync(page));
        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Your watchlist");

        await page.Locator(FirstCardStar).ClickAsync();
        await Assertions.Expect(page.Locator(Count)).ToHaveTextAsync("1");
        var star = page.Locator("[data-watchlist-page] .watch-button");
        await Assertions.Expect(star).ToHaveTextAsync("Watching");

        await page.ReloadAsync();
        await Assertions.Expect(star).ToHaveAttributeAsync("aria-pressed", "true");
        await star.ClickAsync();
        await Assertions.Expect(star).ToHaveTextAsync("Watch");
        await Assertions.Expect(page.Locator(Count)).ToBeHiddenAsync();

        await page.ReloadAsync();
        await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Your watchlist");
    }

    [Fact]
    public async Task The_star_of_an_item_page_is_pressed_with_the_keyboard()
    {
        var page = await site.NewPageAsync();
        await page.GotoAsync(PagePath);
        await page.GotoAsync((await page.Locator(".item-card__link").First.GetAttributeAsync("href"))!);

        var star = page.Locator(".watch-button");
        await star.FocusAsync();
        await page.Keyboard.PressAsync("Enter");

        await Assertions.Expect(star).ToHaveAttributeAsync("aria-pressed", "true");
        await Assertions.Expect(page.Locator("a.toast")).ToHaveAttributeAsync("href", PagePath);
    }

    [Fact]
    public async Task A_full_list_and_a_damaged_list_do_not_break_the_page()
    {
        var page = await site.NewPageAsync();
        await page.GotoAsync(PagePath);
        await page.EvaluateAsync("""
            () => localStorage.setItem("watchlist", JSON.stringify({ version: 1, entries:
                Array.from({ length: 200 }, (_, index) => ({ path: `/cs2/items/no-such-item-${index}/`, addedAt: new Date().toISOString() })) }))
            """);
        await page.ReloadAsync();
        await page.Locator(FirstCardStar).ClickAsync();
        await Assertions.Expect(page.Locator(Count)).ToHaveTextAsync("200");
        await Assertions.Expect(page.Locator(".toast")).ToContainTextAsync("full");

        await page.EvaluateAsync("() => localStorage.setItem('watchlist', '{broken')");
        await page.ReloadAsync();
        await page.Locator(FirstCardStar).ClickAsync();
        await Assertions.Expect(page.Locator(Count)).ToHaveTextAsync("1");
    }

    [Fact]
    public async Task An_item_taken_off_and_put_back_keeps_the_day_it_was_added_and_damaged_entries_are_left_out()
    {
        var page = await site.NewPageAsync();
        await page.GotoAsync(PagePath);
        var item = await page.Locator(".item-card__link").First.GetAttributeAsync("href");
        await page.EvaluateAsync("""
            path => localStorage.setItem("watchlist", JSON.stringify({ version: 1, entries:
                [null, { path: 5 }, { path: "/cs2/items/a/", addedAt: "yesterday" }, { path, addedAt: "2026-01-02T03:04:05.000Z" }] }))
            """, item);
        await page.ReloadAsync();
        var star = page.Locator("[data-watchlist-page] .watch-button");
        await Assertions.Expect(star).ToHaveTextAsync("Watching");

        await star.ClickAsync();
        await Assertions.Expect(star).ToHaveTextAsync("Watch");
        await star.ClickAsync();

        await Assertions.Expect(star).ToHaveTextAsync("Watching");
        await Assertions.Expect(star).ToBeFocusedAsync();
        Assert.Contains("2026-01-02T03:04:05.000Z", await StoredAsync(page), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Without_scripts_there_is_no_dead_button()
    {
        var page = await site.NewPageAsync(javaScriptEnabled: false);
        await page.GotoAsync(PagePath);
        await page.GotoAsync((await page.Locator(".item-card__link").First.GetAttributeAsync("href"))!);

        await Assertions.Expect(page.Locator(".watch-button")).ToBeHiddenAsync();
        await Assertions.Expect(page.Locator(".watch-star")).ToHaveCountAsync(0);
    }

    private static Task<string?> StoredAsync(IPage page) => page.EvaluateAsync<string?>("() => localStorage.getItem('watchlist')");
}
