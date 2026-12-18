using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Site;

internal sealed class SitemapFilesQuery(VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery) : ISitemapFilesQuery
{
    private const string CacheKey = "SitemapFiles";

    public async Task<SitemapFilesReadModel> GetAsync(CancellationToken cancellationToken)
    {
        var result = await cachedQuery.GetOrCreateAsync(
            CacheKey,
            QueryCachePolicyNames.Sitemap,
            [CacheTags.Sitemap],
            async token => new SitemapFilesReadModel(await ReadFilesAsync(token)),
            cancellationToken);

        return result ?? new SitemapFilesReadModel([]);
    }

    private async Task<IReadOnlyList<SitemapFileReadModel>> ReadFilesAsync(CancellationToken cancellationToken)
    {
        var rows = await context.Set<PageIndexState>()
            .AsNoTracking()
            .Where(state => state.State == IndexState.Indexable && state.SitemapFileName != null)
            .GroupBy(state => state.SitemapFileName!)
            .Select(group => new
            {
                FileName = group.Key,
                LastModifiedUtc = group.Max(state => state.ContentChangedAtUtc),
                UrlCount = group.Count(),
            })
            .OrderBy(row => row.FileName)
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new SitemapFileReadModel(row.FileName, row.LastModifiedUtc, row.UrlCount))
            .ToList();
    }
}
