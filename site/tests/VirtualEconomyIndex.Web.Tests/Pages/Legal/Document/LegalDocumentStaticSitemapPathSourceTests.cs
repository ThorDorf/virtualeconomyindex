using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Pages.Legal.Document;
using VirtualEconomyIndex.Web.Seo.Sitemaps;
using System.Data.Common;
using Microsoft.Extensions.Logging.Abstractions;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Content.Documents;

namespace VirtualEconomyIndex.Web.Tests.Pages.Legal.Document;

public sealed class LegalDocumentStaticSitemapPathSourceTests
{
    [Fact]
    public async Task Only_published_documents_are_listed_with_their_last_change()
    {
        var service = new FakeLegalContentDocumentService();
        service.Add(LegalTestDocuments.Create("/legal/privacy/"));
        service.Add(LegalTestDocuments.Create("/legal/terms/", ContentStatus.Draft, "Terms"));
        var source = new LegalDocumentStaticSitemapPathSource(service, NullLogger<LegalDocumentStaticSitemapPathSource>.Instance);

        var urls = new List<SitemapUrl>();
        await foreach (var entry in source.GetUrlsAsync(CancellationToken.None))
        {
            urls.Add(entry);
        }

        var url = Assert.Single(urls);
        Assert.Equal("/legal/privacy/", url.Path);
        Assert.Equal(new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Utc), url.LastModifiedUtc);
        Assert.Equal(5, service.CallCount);
    }

    [Fact]
    public async Task When_the_database_does_not_answer_the_legal_paths_are_left_out_and_the_sitemap_does_not_fail()
    {
        var source = new LegalDocumentStaticSitemapPathSource(new UnavailableDocumentService(), NullLogger<LegalDocumentStaticSitemapPathSource>.Instance);

        var urls = new List<SitemapUrl>();
        await foreach (var entry in source.GetUrlsAsync(CancellationToken.None))
        {
            urls.Add(entry);
        }

        Assert.Empty(urls);
    }

    private sealed class UnavailableDocumentService : IContentDocumentService
    {
        public Task<ContentDocument?> GetByUrlPathAsync(string urlPath, CancellationToken cancellationToken) =>
            throw new UnavailableDatabaseException();

        public Task<IReadOnlyList<ContentSummary>> ListAsync(ContentType contentType, int pageNumber, CancellationToken cancellationToken) =>
            throw new UnavailableDatabaseException();
    }

    private sealed class UnavailableDatabaseException : DbException
    {
        public UnavailableDatabaseException()
            : base("The database does not answer.")
        {
        }
    }
}
