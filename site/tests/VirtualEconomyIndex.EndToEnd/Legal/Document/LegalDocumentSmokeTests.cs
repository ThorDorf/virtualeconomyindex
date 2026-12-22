using System.Net;
using VirtualEconomyIndex.EndToEnd.PageSupport;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Legal.Document;

/// <summary>The legal pages against the running application, with and without JavaScript.</summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class LegalDocumentSmokeTests(SiteFixture site)
{
    [Fact]
    public Task A_published_document_shows_its_heading() =>
        PageSmoke.RunAsync(site, "/legal/privacy/", async page =>
            Assert.Equal("Privacy Policy", (await page.Locator("main h1").InnerTextAsync()).Trim()));

    [Fact]
    public async Task An_unknown_document_is_not_found_with_JavaScript_on_and_off()
    {
        foreach (var javaScriptEnabled in new[] { true, false })
        {
            var page = await site.NewPageAsync(javaScriptEnabled);
            try
            {
                var response = await page.GotoAsync("/legal/unknown/");

                Assert.Equal(HttpStatusCode.NotFound, (HttpStatusCode)response!.Status);
            }
            finally
            {
                await page.Context.CloseAsync();
            }
        }
    }
}
