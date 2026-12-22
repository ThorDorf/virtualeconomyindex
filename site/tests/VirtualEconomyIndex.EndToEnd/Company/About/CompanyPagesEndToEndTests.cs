using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Company.About;

/// <summary><c>/about/</c> and <c>/contact/</c> in the running application, with and without JavaScript.</summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class CompanyPagesEndToEndTests(SiteFixture site)
{
    [Theory]
    [InlineData("/about/")]
    [InlineData("/contact/")]
    public Task Company_page_is_published_with_one_main_heading(string path) =>
        PageSmoke.RunAsync(site, path, async page => Assert.Equal(1, await page.Locator("main h1").CountAsync()));
}
