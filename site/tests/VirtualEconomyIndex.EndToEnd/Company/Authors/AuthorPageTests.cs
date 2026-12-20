using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Company.Authors;

/// <summary>
/// The author page in the running application. The local and continuous-integration databases hold no author rows (the
/// content import job is the only writer of <c>content_pages</c>), so the author page itself is covered by the integration
/// test; here the not-found rule is checked with JavaScript on and off.
/// </summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class AuthorPageTests(SiteFixture site)
{
    private const string UnknownAuthorPath = "/authors/page-author-end-to-end-missing/";

    [Fact]
    public async Task An_unknown_author_is_not_found_with_javascript_enabled_and_disabled()
    {
        foreach (var javaScriptEnabled in new[] { true, false })
        {
            var page = await site.NewPageAsync(javaScriptEnabled);
            try
            {
                var response = await page.GotoAsync(UnknownAuthorPath);

                Assert.NotNull(response);
                Assert.Equal(404, response!.Status);
            }
            finally
            {
                await page.Context.CloseAsync();
            }
        }
    }
}
