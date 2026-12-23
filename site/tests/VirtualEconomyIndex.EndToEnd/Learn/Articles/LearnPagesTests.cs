using VirtualEconomyIndex.EndToEnd.Methodology.Pages;
using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Learn.Articles;

/// <summary>
/// <c>/learn/</c> links to an article (WEB-041 step 6). The article rows of the sample data have no file in the repository, so
/// the article page itself (byline, takeaways, contents, live price) is checked by the integration test, which writes its own
/// files. The sample data is loaded once by the fixture of the methodology tests.
/// </summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class LearnPagesTests(SiteFixture site, MethodologyPagesTests.SampleDataLoaded sampleDataLoaded) : IClassFixture<MethodologyPagesTests.SampleDataLoaded>
{
    [Fact]
    public async Task The_hub_opens_from_the_header_and_links_only_to_articles_that_answer()
    {
        Assert.True(sampleDataLoaded.Loaded, sampleDataLoaded.Output);

        await PageSmoke.RunAsync(site, "/learn/", async hub =>
        {
            Assert.Equal("Learn", (await hub.Locator("main h1").InnerTextAsync()).Trim());
            // The sample articles have no text file, so the hub lists none of them; the integration tests cover the list.
            foreach (var link in await hub.Locator("main a[href^='/learn/']").AllAsync())
            {
                var response = await hub.APIRequest.GetAsync(new Uri(new Uri(hub.Url), await link.GetAttributeAsync("href")).AbsoluteUri);
                Assert.Equal(200, response.Status);
            }

            Assert.True(await hub.Locator("header a[href='/learn/']").CountAsync() > 0);
        });
    }
}
