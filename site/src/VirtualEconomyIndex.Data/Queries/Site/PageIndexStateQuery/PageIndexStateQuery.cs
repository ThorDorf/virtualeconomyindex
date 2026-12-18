using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Site;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Site;
#pragma warning restore IDE0130

internal sealed class PageIndexStateQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery) : IPageIndexStateQuery
{
    private const string CachePolicyName = QueryCachePolicyNames.ItemList;

    public Task<PageIndexStateReadModel?> GetAsync(string urlPath, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(urlPath);

        return cachedQuery.GetOrCreateAsync(
            $"page-index-state:{urlPath}",
            CachePolicyName,
            [CacheTags.Sitemap],
            token => ReadAsync(urlPath, token),
            cancellationToken);
    }

    private Task<PageIndexStateReadModel?> ReadAsync(string urlPath, CancellationToken cancellationToken)
    {
        // One statement: the unique index uq_page_index_states_url_path, and a left join to release_cohorts
        // through the Cohort navigation (a null cohort gives null cohort members).
        return context.Set<PageIndexState>()
            .AsNoTracking()
            .Where(state => state.UrlPath == urlPath)
            .Select(state => new PageIndexStateReadModel(
                state.Identifier,
                state.PageType,
                state.GameIdentifier,
                state.EntityIdentifier,
                state.UrlPath,
                state.State,
                state.PassesDataQuality,
                state.Cohort == null ? null : state.Cohort.CohortNumber,
                state.Cohort == null ? null : state.Cohort.Status,
                state.ReleasedAtUtc,
                state.PrunedAtUtc != null,
                state.ContentChangedAtUtc,
                state.SitemapFileName))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
