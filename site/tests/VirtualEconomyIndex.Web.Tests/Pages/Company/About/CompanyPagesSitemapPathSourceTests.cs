using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.Company.About;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Tests.Pages.Company.About;

public sealed class CompanyPagesSitemapPathSourceTests
{
    [Fact]
    public async Task Only_published_company_pages_are_listed_with_their_change_time()
    {
        var modified = new DateTime(2026, 12, 18, 0, 0, 0, DateTimeKind.Utc);
        var source = new CompanyPagesSitemapPathSource(new FakeCompanyContentDocumentService(
            Document(CompanyPageModel.AboutPath, ContentStatus.Published, modified),
            Document(CompanyPageModel.ContactPath, ContentStatus.Draft, modified)));

        var urls = new List<SitemapUrl>();
        await foreach (var url in source.GetUrlsAsync(CancellationToken.None))
        {
            urls.Add(url);
        }

        Assert.Equal([new SitemapUrl("/about/", modified)], urls);
    }

    [Fact]
    public async Task Missing_company_files_give_no_sitemap_paths()
    {
        var source = new CompanyPagesSitemapPathSource(new FakeCompanyContentDocumentService());

        var urls = new List<SitemapUrl>();
        await foreach (var url in source.GetUrlsAsync(CancellationToken.None))
        {
            urls.Add(url);
        }

        Assert.Empty(urls);
    }

    private static ContentDocument Document(string urlPath, ContentStatus status, DateTime modified)
    {
        var frontMatter = new ContentFrontMatter
        {
            Title = "Title",
            Description = "A description of the company page.",
            Type = ContentFileType.Page,
            Status = status,
        };
        var body = new ContentBody([new HtmlContentSegment(new HtmlString("<p>Text.</p>"), true)], [], 1, []);
        return new ContentDocument(frontMatter, body, urlPath, modified);
    }
}
