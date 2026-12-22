using Microsoft.Playwright;
using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Search.Results;

/// <summary>The search page with and without JavaScript (task WEB-043 step 5). Needs the sample data in the database.</summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class SearchEndToEndTests(SiteFixture site)
{
    [Fact]
    public async Task Searching_from_the_header_form_finds_the_item()
    {
        var page = await site.NewPageAsync(javaScriptEnabled: false);
        await page.GotoAsync("/cs2/cases/");

        await page.Locator("header form.search-box input[name=q]").First.FillAsync("redline");
        await page.Locator("header form.search-box input[name=q]").First.PressAsync("Enter");

        await page.WaitForURLAsync("**/search/?q=redline");
        await page.Locator("main .item-card").GetByRole(AriaRole.Link, new() { Name = "AK-47 | Redline" }).First.WaitForAsync();
        Assert.StartsWith("All (", await page.Locator("main .choice-control__link[aria-current]").InnerTextAsync(), StringComparison.Ordinal);
        await page.Context.CloseAsync();
    }

    [Theory]
    [InlineData("/search/?q=zzzzqqq", "No results for 'zzzzqqq'")]
    [InlineData("/search/?q=%3Cb%3Ex%3C%2Fb%3E", "<b>x</b>")]
    public async Task Nothing_found_shows_the_empty_state_with_the_query_as_text(string path, string expected)
    {
        await PageSmoke.RunAsync(site, path, async page =>
            Assert.Contains(expected, await page.Locator("main").InnerTextAsync(), StringComparison.Ordinal));
    }
}
