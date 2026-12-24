using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Indexes.List;

/// <summary>The sitemap entry of the index list (convention W13); none before an index has a value.</summary>
public sealed class IndexesStaticSitemapPathSource(IIndexListQuery indexListQuery, TimeProvider timeProvider) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        if (!(await indexListQuery.GetAsync(cancellationToken)).Indexes.Any(index => index.CurrentValue is not null))
        {
            return [];
        }

        var today = DateTime.SpecifyKind(timeProvider.GetUtcNow().UtcDateTime.Date, DateTimeKind.Utc);
        return [new SitemapUrl("/indexes/", today)];
    }
}
