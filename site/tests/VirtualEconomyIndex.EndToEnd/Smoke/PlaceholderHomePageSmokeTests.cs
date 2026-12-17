using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Smoke;

[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class PlaceholderHomePageSmokeTests(SiteFixture site)
{
    private const string PlaceholderTitle = "Virtual Economy Index";

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Home_page_shows_the_placeholder_title(bool javaScriptEnabled)
    {
        var page = await site.NewPageAsync(javaScriptEnabled);
        var response = await page.GotoAsync("/");

        Assert.Equal(200, response!.Status);
        Assert.Equal(PlaceholderTitle, await page.TitleAsync());
        Assert.Equal(PlaceholderTitle, await page.Locator("h1").InnerTextAsync());
    }

    [Fact]
    public async Task Health_answers_200_without_a_cookie()
    {
        var page = await site.NewPageAsync();
        var response = await page.APIRequest.GetAsync("/health");

        Assert.Equal(200, response.Status);
        Assert.DoesNotContain(response.HeadersArray, header => string.Equals(header.Name, "Set-Cookie", StringComparison.OrdinalIgnoreCase));
    }
}
