using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Home.Shell;

[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class HomePageEndToEndTests(SiteFixture site)
{
    [Fact]
    public async Task The_home_page_shows_the_heading_no_dead_game_link_and_a_tool_link_with_and_without_javascript()
    {
        await PageSmoke.RunAsync(site, "/", async page =>
        {
            Assert.Equal("The index of virtual economies.", await page.Locator("h1").InnerTextAsync());
            // A game is linked only once its hub answers (owner report 2026-12-20); the Counter-Strike 2 hub is not built yet.
            var gameLinkCount = await page.Locator("main a[href='/cs2/']").CountAsync();
            var hubResponse = await page.APIRequest.GetAsync("/cs2/");
            Assert.True(gameLinkCount == 0 || hubResponse.Status == 200, "The page links to the Counter-Strike 2 hub, which does not answer.");

            // No tool page task has registered a tool yet, so the "Tools" section is omitted. Once one has, the section must
            // hold at least one link into /cs2/tools/ (WEB-008 step 5).
            var toolHeadingCount = await page.Locator("main h2#tools-heading").CountAsync();
            var toolLinkCount = await page.Locator("main a[href^='/cs2/tools/']").CountAsync();
            Assert.True(toolHeadingCount == 0 || toolLinkCount >= 1, "The Tools section has no tool link.");
            Assert.True(toolHeadingCount == 1 || toolLinkCount == 0, "A tool link is shown without the Tools section.");
        });
    }
}
