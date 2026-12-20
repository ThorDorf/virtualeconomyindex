using VirtualEconomyIndex.EndToEnd.Shared;

namespace VirtualEconomyIndex.EndToEnd.Company.About;

/// <summary>
/// <c>/about/</c> and <c>/contact/</c> in the running application. Their content files are drafts until the owner's texts
/// are published (<c>content:company-pages</c>), so the application answers 404 for both; the 200 path with its H1 and the
/// footer column is covered by the integration tests with fixture files.
/// </summary>
[Collection("Site")]
[Trait("Category", "EndToEnd")]
public sealed class CompanyPagesEndToEndTests(SiteFixture site)
{
    [Theory]
    [InlineData(true, "/about/")]
    [InlineData(false, "/about/")]
    [InlineData(true, "/contact/")]
    [InlineData(false, "/contact/")]
    public async Task Company_page_answers_404_while_its_content_file_is_a_draft(bool javaScriptEnabled, string path)
    {
        var page = await site.NewPageAsync(javaScriptEnabled);

        var response = await page.GotoAsync(path);

        Assert.NotNull(response);
        Assert.Equal(404, response!.Status);
    }
}
