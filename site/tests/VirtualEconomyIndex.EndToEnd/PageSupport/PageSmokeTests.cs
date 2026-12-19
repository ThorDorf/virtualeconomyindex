using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.PageSupport;

[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class PageSmokeTests(SiteFixture site)
{
    [Fact]
    public async Task The_smoke_run_opens_the_page_twice_and_runs_the_assertions_each_time()
    {
        var runs = 0;

        await PageSmoke.RunAsync(site, "/", async page =>
        {
            runs++;
            Assert.False(string.IsNullOrWhiteSpace(await page.Locator("h1").InnerTextAsync()));
        });

        Assert.Equal(2, runs);
    }

    [Fact]
    public async Task The_smoke_run_fails_for_a_missing_page()
    {
        await Assert.ThrowsAnyAsync<Xunit.Sdk.XunitException>(() =>
            PageSmoke.RunAsync(site, "/page-support-smoke-test-missing-page/", _ => Task.CompletedTask));
    }
}
