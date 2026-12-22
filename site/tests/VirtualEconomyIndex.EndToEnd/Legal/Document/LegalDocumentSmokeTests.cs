using System.Net;
using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Legal.Document;

/// <summary>
/// The legal pages against the running application. The five files of <c>content/legal/</c> are drafts until the owner's
/// legal review (task CNT-009), so the real application answers 404 and the page smoke test (status 200) cannot run yet.
/// When a document is published and imported, add a <c>PageSmoke.RunAsync</c> case for it.
/// </summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class LegalDocumentSmokeTests(SiteFixture site)
{
    [Theory]
    [InlineData("/legal/unknown/")]
    [InlineData("/legal/privacy/")]
    public async Task Unknown_and_draft_legal_documents_are_not_found_with_JavaScript_on_and_off(string path)
    {
        foreach (var javaScriptEnabled in new[] { true, false })
        {
            var page = await site.NewPageAsync(javaScriptEnabled);
            try
            {
                var response = await page.GotoAsync(path);

                Assert.Equal(HttpStatusCode.NotFound, (HttpStatusCode)response!.Status);
            }
            finally
            {
                await page.Context.CloseAsync();
            }
        }
    }
}
