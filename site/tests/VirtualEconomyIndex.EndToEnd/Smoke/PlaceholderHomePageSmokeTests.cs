using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Smoke;

[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class PlaceholderHomePageSmokeTests(SiteFixture site)
{
    private const string SiteName = "Virtual Economy Index";

    private const string Headline = "The index of virtual economies.";

    /// <summary>
    /// The real home page (WEB-008, route order 0) has replaced the placeholder at <c>/</c>; it keeps the site name at the
    /// start of its title, and its H1 is the headline of decision TECH-15.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Home_page_shows_the_site_name(bool javaScriptEnabled)
    {
        var page = await site.NewPageAsync(javaScriptEnabled);
        var response = await page.GotoAsync("/");

        Assert.Equal(200, response!.Status);
        Assert.StartsWith(SiteName, await page.TitleAsync(), StringComparison.Ordinal);
        Assert.Equal(Headline, await page.Locator("h1").InnerTextAsync());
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
