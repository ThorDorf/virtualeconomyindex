using VirtualEconomyIndex.EndToEnd.Methodology.Pages;
using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Updates;

/// <summary>
/// <c>/cs2/updates/</c> in a browser (task WEB-033). The update of the sample data has no file in the repository, so the update page
/// itself is checked by the integration test, which writes its own files.
/// </summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class UpdateListTests(SiteFixture site, MethodologyPagesTests.SampleDataLoaded sampleDataLoaded) : IClassFixture<MethodologyPagesTests.SampleDataLoaded>
{
    [Fact]
    public async Task The_list_opens_and_is_linked_in_the_footer()
    {
        Assert.True(sampleDataLoaded.Loaded, sampleDataLoaded.Output);

        await PageSmoke.RunAsync(site, "/cs2/updates/", async list =>
        {
            Assert.Equal("Counter-Strike 2 updates", (await list.Locator("main h1").InnerTextAsync()).Trim());
            Assert.True(await list.Locator("footer a[href='/cs2/updates/']").CountAsync() > 0);
        });
    }
}
