using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Site;

internal sealed class SitemapUrlsQuery(VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery) : ISitemapUrlsQuery
{
    private const string CacheKeyPrefix = "SitemapUrls";

    public Task<SitemapUrlsReadModel?> GetAsync(string fileName, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(fileName);

        return cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:{fileName}",
            QueryCachePolicyNames.Sitemap,
            [CacheTags.Sitemap],
            async token => await ReadFileAsync(fileName, token),
            cancellationToken);
    }

    private async Task<SitemapUrlsReadModel?> ReadFileAsync(string fileName, CancellationToken cancellationToken)
    {
        var rows = await context.Set<PageIndexState>()
            .AsNoTracking()
            .Where(state => state.State == IndexState.Indexable && state.SitemapFileName == fileName)
            .OrderBy(state => state.UrlPath)
            .Select(state => new { state.UrlPath, state.ContentChangedAtUtc })
            .ToListAsync(cancellationToken);

        if (rows.Count == 0)
        {
            return null;
        }

        var urls = rows
            .Select(row => new SitemapUrlReadModel(row.UrlPath, DateTime.SpecifyKind(row.ContentChangedAtUtc, DateTimeKind.Utc)))
            .ToList();

        return new SitemapUrlsReadModel(fileName, urls);
    }
}
