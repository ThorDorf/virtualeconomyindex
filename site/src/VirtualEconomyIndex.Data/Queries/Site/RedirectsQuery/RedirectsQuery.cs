using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Domain.UrlRedirects;

namespace VirtualEconomyIndex.Data.Queries.Site;

internal sealed class RedirectsQuery(VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery) : IRedirectsQuery
{
    private const string CacheKey = "Redirects";

    public async Task<RedirectsReadModel> GetAsync(CancellationToken cancellationToken)
    {
        var redirects = await cachedQuery.GetOrCreateAsync(
            CacheKey,
            QueryCachePolicyNames.Sitemap,
            [CacheTags.Sitemap],
            token => ReadAsync(token),
            cancellationToken);

        return redirects ?? new RedirectsReadModel(new Dictionary<string, RedirectRule>(StringComparer.Ordinal));
    }

    private async Task<RedirectsReadModel?> ReadAsync(CancellationToken cancellationToken)
    {
        // One statement reading the whole table; a full scan is intended.
        var rows = await context.Set<UrlRedirect>()
            .AsNoTracking()
            .Select(redirect => new { redirect.FromPath, redirect.ToPath, redirect.StatusCode })
            .ToListAsync(cancellationToken);

        var rulesByFromPath = new Dictionary<string, RedirectRule>(StringComparer.Ordinal);
        foreach (var row in rows)
        {
            rulesByFromPath[row.FromPath] = new RedirectRule(row.FromPath, row.ToPath, row.StatusCode);
        }

        return new RedirectsReadModel(rulesByFromPath);
    }
}
