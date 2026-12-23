using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Statistics.Topic;

/// <summary>The statistics pages in the static sitemap, each only while its text is published.</summary>
public sealed class StatisticsSitemapPathSource(IContentDocumentService contentDocumentService) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        var urls = new List<SitemapUrl>();
        foreach (var topic in StatisticsTopicDescriptor.All)
        {
            var document = await contentDocumentService.GetByUrlPathAsync(StatisticsPaths.Topic(topic.Slug), cancellationToken);
            if (document is { FrontMatter.Status: ContentStatus.Published })
            {
                urls.Add(new SitemapUrl(document.UrlPath, document.ModifiedAtUtc));
            }
        }

        return urls;
    }
}
