using Microsoft.Playwright;
using VirtualEconomyIndex.EndToEnd.Methodology.Pages;
using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Glossary.Terms;

/// <summary>
/// <c>/glossary/</c> links to <c>/glossary/float-value/</c>, which shows the definition and the example (WEB-042 step 6). The
/// only glossary row of the sample data is that of <c>float-value</c>, so the related terms, which need at least two published
/// targets, are checked by the integration test, which stores the rows itself. The sample data is loaded once by the fixture of
/// the methodology tests.
/// </summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class GlossaryPagesTests(SiteFixture site, MethodologyPagesTests.SampleDataLoaded sampleDataLoaded) : IClassFixture<MethodologyPagesTests.SampleDataLoaded>
{
    private const string FloatValuePath = "/glossary/float-value/";

    [Fact]
    public async Task The_hub_links_to_the_float_value_term()
    {
        Assert.True(sampleDataLoaded.Loaded, sampleDataLoaded.Output);

        await PageSmoke.RunAsync(site, "/glossary/", async hub =>
        {
            Assert.Equal("Glossary", (await hub.Locator("main h1").InnerTextAsync()).Trim());
            Assert.True(await hub.Locator($"main a[href='{FloatValuePath}']").CountAsync() > 0);
        });
    }

    [Fact]
    public async Task The_term_page_shows_the_definition_and_the_example()
    {
        Assert.True(sampleDataLoaded.Loaded, sampleDataLoaded.Output);

        await PageSmoke.RunAsync(site, FloatValuePath, async term =>
        {
            Assert.Equal("Float value", (await term.Locator("main h1").InnerTextAsync()).Trim());
            Assert.StartsWith("A float value is", (await term.Locator("main .glossary-term__definition").InnerTextAsync()).Trim(), StringComparison.Ordinal);
            Assert.True(await term.Locator("main h2", new PageLocatorOptions { HasTextString = "Example" }).CountAsync() > 0);
            Assert.True(await term.Locator("nav[aria-label] a[href='/glossary/']").CountAsync() > 0);
        });
    }
}
